package io.github.slukashov.handlerjump

import com.intellij.openapi.project.Project
import com.intellij.openapi.wm.ToolWindowManager
import java.util.concurrent.CopyOnWriteArrayList

data class GraphEdge(val messageName: String, val targetName: String, val kind: String)

/**
 * Project-level service that holds the latest dependency graph edges and
 * notifies registered listeners (the tool window tree panel) on EDT.
 */
class HandlerJumpGraphPanel(private val project: Project) {

    private val listeners = CopyOnWriteArrayList<Runnable>()

    @Volatile private var _edges: List<GraphEdge> = emptyList()
    @Volatile private var _error: String? = null
    @Volatile private var _building: String? = null

    fun currentEdges(): List<GraphEdge> = _edges
    fun currentError(): String? = _error
    fun currentBuilding(): String? = _building

    /** Call from EDT only. */
    fun showBuilding(label: String) {
        _building = label
        _error = null
        listeners.forEach { it.run() }
        ToolWindowManager.getInstance(project).getToolWindow("HandlerJump")?.show(null)
    }

    /** Call from EDT only. */
    fun showEdges(edges: List<GraphEdge>) {
        _edges = edges
        _error = null
        _building = null
        listeners.forEach { it.run() }
        ToolWindowManager.getInstance(project).getToolWindow("HandlerJump")?.show(null)
    }

    /** Call from EDT only. */
    fun showError(message: String) {
        _edges = emptyList()
        _error = message
        _building = null
        listeners.forEach { it.run() }
        ToolWindowManager.getInstance(project).getToolWindow("HandlerJump")?.show(null)
    }

    fun addListener(l: Runnable) = listeners.add(l)

    companion object {
        fun getInstance(project: Project): HandlerJumpGraphPanel =
            project.getService(HandlerJumpGraphPanel::class.java)
    }
}
