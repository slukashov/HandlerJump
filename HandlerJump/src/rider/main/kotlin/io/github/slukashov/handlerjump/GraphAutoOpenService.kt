package io.github.slukashov.handlerjump

import com.intellij.notification.NotificationGroupManager
import com.intellij.notification.NotificationType
import com.intellij.openapi.Disposable
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import java.io.File
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit

/**
 * Project-level service that polls for the done flag written by [ShowFlowContextAction]
 * (C# Alt+Enter context action). When the flag appears, parses the edges file and
 * populates [HandlerJumpGraphPanel] so the tool window updates automatically.
 */
class GraphAutoOpenService(private val project: Project) : Disposable {

    private val buildingFile = File(System.getProperty("java.io.tmpdir"), "handlerjump-altenter-building.flag")
    private val doneFile     = File(System.getProperty("java.io.tmpdir"), "handlerjump-altenter-done.flag")

    private val scheduler = Executors.newSingleThreadScheduledExecutor { r ->
        Thread(r, "HandlerJump.GraphAutoOpen").also { it.isDaemon = true }
    }

    init {
        // Delete flag files left from the previous IDE session so a stale building flag
        // doesn't trigger "Building graph…" on every project open.
        buildingFile.delete()
        doneFile.delete()
        File(doneFile.parent, "handlerjump-altenter-done-claimed.flag").delete()

        scheduler.scheduleWithFixedDelay(::checkAndOpen, 300, 300, TimeUnit.MILLISECONDS)
    }

    private fun checkAndOpen() {
        try {
            checkAndOpenInternal()
        } catch (_: Exception) {
            // Never let an exception kill the ScheduledExecutorService — it silently
            // stops scheduling future runs if the task throws.
        }
    }

    private fun checkAndOpenInternal() {
        val isDone = doneFile.exists()

        // Only show "Building…" if we don't already have the result — avoids a race
        // where a stale building flag is seen after showEdges() already ran, which
        // would overwrite the graph display back to "Building…" and leave it stuck.
        if (!isDone && buildingFile.exists()) {
            val label = runCatching {
                val content = buildingFile.readText().trim()
                if (content.startsWith("name:")) content.removePrefix("name:") else "dependency graph"
            }.getOrDefault("dependency graph")

            ApplicationManager.getApplication().invokeLater {
                if (project.isDisposed) return@invokeLater
                val panel = HandlerJumpGraphPanel.getInstance(project)
                panel.showBuilding(label)
            }
        }

        if (!isDone) return

        // Delete building flag first so future polls don't see a stale one.
        buildingFile.delete()

        // Atomically claim the done file by renaming it before reading.
        // Prevents a race where C# overwrites it mid-read (new preview arriving).
        val claimed = File(doneFile.parent, "handlerjump-altenter-done-claimed.flag")
        if (!doneFile.renameTo(claimed)) return   // another poll already claimed it
        val doneContent = runCatching { claimed.readText() }.getOrDefault("error:unknown")
        claimed.delete()

        // Done flag format for AltEnter path:
        //   "ok\nMsg|Target|Kind\n..."  — edges embedded inline (atomic, no race with edges file)
        //   "error:message"
        val firstLine = doneContent.lineSequence().firstOrNull()?.trim() ?: "error:unknown"

        ApplicationManager.getApplication().invokeLater {
            if (project.isDisposed) return@invokeLater
            val panel = HandlerJumpGraphPanel.getInstance(project)

            if (firstLine.startsWith("error:")) {
                val msg = firstLine.removePrefix("error:")
                panel.showError(msg)
                NotificationGroupManager.getInstance()
                    .getNotificationGroup("HandlerJump")
                    ?.createNotification("HandlerJump: $msg", NotificationType.ERROR)
                    ?.notify(project)
            } else {
                val edges = parseEdgesFromText(doneContent)
                panel.showEdges(edges)
            }
        }
    }

    private fun parseEdgesFromText(text: String): List<GraphEdge> =
        text.lineSequence().drop(1).filter { it.isNotBlank() }.mapNotNull { line ->
            val p = line.split("|", limit = 3)
            if (p.size == 3) GraphEdge(p[0], p[1], p[2]) else null
        }.toList()

    override fun dispose() {
        scheduler.shutdown()
    }
}
