package io.github.slukashov.handlerjump

import com.intellij.ide.util.PropertiesComponent
import com.intellij.openapi.application.invokeLater
import com.intellij.openapi.project.DumbAware
import com.intellij.openapi.project.Project
import com.intellij.openapi.startup.StartupActivity
import com.intellij.openapi.wm.ToolWindowAnchor
import com.intellij.openapi.wm.ToolWindowManager

/**
 * Forces [GraphAutoOpenService] instantiation on project open.
 * Without this, it stays lazy and the polling scheduler never starts —
 * Alt+Enter preview flags written by C# would never be detected.
 *
 * Also enforces the bottom anchor once per IDE installation and hides
 * the tool window on first open so it doesn't clutter the layout until
 * the user explicitly invokes Alt+Enter → Preview dependency flow.
 */
class GraphAutoOpenStartupActivity : StartupActivity.DumbAware {

    companion object {
        private const val ANCHOR_APPLIED_KEY = "handlerjump.anchor.bottom.applied.v1"
    }

    override fun runActivity(project: Project) {
        project.getService(GraphAutoOpenService::class.java)
        applyWindowDefaults(project)
    }

    private fun applyWindowDefaults(project: Project) {
        val props = PropertiesComponent.getInstance()
        if (props.getBoolean(ANCHOR_APPLIED_KEY, false)) return

        invokeLater {
            val wm = ToolWindowManager.getInstance(project)
            val tw = wm.getToolWindow("HandlerJump") ?: return@invokeLater
            if (tw.anchor != ToolWindowAnchor.BOTTOM) {
                tw.setAnchor(ToolWindowAnchor.BOTTOM, null)
            }
            tw.hide()
            props.setValue(ANCHOR_APPLIED_KEY, true)
        }
    }
}
