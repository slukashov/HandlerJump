package io.github.slukashov.handlerjump

import com.intellij.icons.AllIcons
import com.intellij.ide.DataManager
import com.intellij.openapi.actionSystem.AnAction
import com.intellij.openapi.actionSystem.AnActionEvent
import com.intellij.openapi.actionSystem.DefaultActionGroup
import com.intellij.openapi.fileChooser.FileChooserFactory
import com.intellij.openapi.fileChooser.FileSaverDescriptor
import com.intellij.openapi.project.Project
import com.intellij.openapi.ui.popup.JBPopupFactory
import com.intellij.openapi.wm.ToolWindow
import com.intellij.openapi.wm.ToolWindowFactory
import com.intellij.ui.components.JBScrollPane
import com.intellij.ui.content.ContentFactory
import java.awt.BorderLayout
import java.awt.FlowLayout
import java.awt.Toolkit
import java.awt.datatransfer.StringSelection
import java.io.File
import javax.swing.BorderFactory
import javax.swing.JButton
import javax.swing.JEditorPane
import javax.swing.JPanel

class HandlerJumpToolWindowFactory : ToolWindowFactory {
    @Suppress("OVERRIDE_DEPRECATION")
    override fun isApplicable(project: Project): Boolean = true

    override fun createToolWindowContent(project: Project, toolWindow: ToolWindow) {
        val panel = HandlerJumpGraphPanel.getInstance(project)
        val flowPanel = FlowPanel(panel)
        val content = ContentFactory.getInstance().createContent(flowPanel, "", false)
        toolWindow.contentManager.addContent(content)
    }
}

/**
 * Renders the dependency graph as an HTML flow diagram using Swing's built-in HTML
 * renderer — no JCEF required. Each message is shown as a horizontal chain:
 *
 *   [Message] → [PipelineBehavior…] → [Handler / Consumer / Saga]
 *
 * Color coding: message=blue, pipeline=gold, handler=green, consumer=sky,
 * saga=purple, validator=orange.
 */
internal class FlowPanel(private val data: HandlerJumpGraphPanel) : JPanel(BorderLayout()) {

    private val mmdFile  = File(System.getProperty("java.io.tmpdir"), "handlerjump-graph.mmd")
    private val pumlFile = File(System.getProperty("java.io.tmpdir"), "handlerjump-graph.puml")

    private val exportBtn = JButton(AllIcons.Actions.Download).apply {
        toolTipText        = "Export diagram (Mermaid / PlantUML)…"
        isBorderPainted    = false
        isContentAreaFilled = false
        isFocusPainted     = false
        isEnabled          = false
        preferredSize      = java.awt.Dimension(22, 22)
        addActionListener { showExportMenu() }
    }

    private val editor = JEditorPane("text/html", placeholder()).also {
        it.isEditable = false
        it.putClientProperty(JEditorPane.HONOR_DISPLAY_PROPERTIES, true)
    }

    init {
        val toolbar = JPanel(FlowLayout(FlowLayout.LEFT, 4, 2)).apply {
            border = BorderFactory.createEmptyBorder(2, 4, 2, 4)
            add(exportBtn)
        }
        add(toolbar, BorderLayout.NORTH)
        add(JBScrollPane(editor), BorderLayout.CENTER)
        data.addListener(Runnable { refresh() })
        refresh()
    }

    private fun showExportMenu() {
        val group = DefaultActionGroup().apply {
            add(action("Copy Mermaid (.mmd)",  AllIcons.Actions.Copy)        { copyFile(mmdFile) })
            add(action("Copy PlantUML (.puml)", AllIcons.Actions.Copy)        { copyFile(pumlFile) })
            addSeparator()
            add(action("Save as .mmd…",  AllIcons.Actions.MenuSaveall) { saveFile(mmdFile,  "mmd",  "Mermaid Diagram") })
            add(action("Save as .puml…", AllIcons.Actions.MenuSaveall) { saveFile(pumlFile, "puml", "PlantUML Diagram") })
        }
        JBPopupFactory.getInstance()
            .createActionGroupPopup(null, group, DataManager.getInstance().getDataContext(exportBtn),
                JBPopupFactory.ActionSelectionAid.SPEEDSEARCH, false)
            .showUnderneathOf(exportBtn)
    }

    private fun action(text: String, icon: javax.swing.Icon, body: () -> Unit) =
        object : AnAction(text, null, icon) {
            override fun actionPerformed(e: AnActionEvent) = body()
        }

    private fun setExportEnabled(enabled: Boolean) {
        exportBtn.isEnabled = enabled
    }

    private fun copyFile(file: File) {
        val content = runCatching { file.readText() }.getOrNull() ?: return
        Toolkit.getDefaultToolkit().systemClipboard.setContents(StringSelection(content), null)
    }

    private fun saveFile(source: File, ext: String, description: String) {
        val content = runCatching { source.readText() }.getOrNull() ?: return
        val descriptor = FileSaverDescriptor("Save $description", "", ext)
        val wrapper = FileChooserFactory.getInstance()
            .createSaveFileDialog(descriptor, null as Project?)
            .save("handlerjump-graph") ?: return
        runCatching { wrapper.getFile().writeText(content) }
    }

    private fun refresh() {
        val hasEdges = data.currentBuilding() == null && data.currentError() == null && data.currentEdges().isNotEmpty()
        setExportEnabled(hasEdges)
        editor.text = when {
            data.currentBuilding() != null ->
                "<html><body style='margin:8px;font-family:sans-serif;color:#888'>" +
                "⏳ Building graph for <b>${data.currentBuilding()}</b>…" +
                "</body></html>"
            data.currentError() != null ->
                "<html><body style='margin:8px'><b>Error:</b> ${data.currentError()}</body></html>"
            else ->
                buildHtml(data.currentEdges())
        }
        editor.caretPosition = 0
    }

    private fun buildHtml(edges: List<GraphEdge>): String {
        if (edges.isEmpty()) return placeholder()

        val sb = StringBuilder()
        sb.append("<html><body style='margin:8px;font-family:sans-serif'>")

        edges.groupBy { it.messageName }.toSortedMap().forEach { (msg, msgEdges) ->
            val pipelines  = msgEdges.filter { it.kind == "PipelineBehavior" }.sortedBy { it.targetName }
            val validators = msgEdges.filter { it.kind == "Validator" }.sortedBy { it.targetName }
            // Handlers, consumers, sagas — the terminal destinations.
            val terminals  = msgEdges.filter { it.kind != "PipelineBehavior" && it.kind != "Validator" }
                                     .sortedBy { it.targetName }

            // Main execution chain: Message → Pipelines → Handlers/Consumers/Sagas
            sb.append("<table border='0' cellpadding='0' cellspacing='4'><tr valign='middle'>")
            sb.append(box(msg, "#BBDEFB", "#1565C0"))

            pipelines.forEach { e ->
                sb.append(arrow())
                sb.append(box(e.targetName, "#FFF9C4", "#F57F17"))
            }

            terminals.forEach { e ->
                sb.append(arrow())
                sb.append(box(e.targetName, bgFor(e.kind), borderFor(e.kind)))
            }

            sb.append("</tr></table>")

            // Validators are called by a ValidationBehavior pipeline, not after the handler.
            // Show them as a separate "validates:" row so the main chain order stays correct.
            if (validators.isNotEmpty()) {
                sb.append("<table border='0' cellpadding='2' cellspacing='0'><tr valign='middle'>")
                sb.append("<td><font color='#888888'>&nbsp;&nbsp;validates:&nbsp;</font></td>")
                validators.forEach { e ->
                    sb.append(box(e.targetName, "#FFCCBC", "#BF360C"))
                    sb.append("<td>&nbsp;</td>")
                }
                sb.append("</tr></table>")
            }

            sb.append("<br>")
        }

        sb.append("</body></html>")
        return sb.toString()
    }

    // A single colored box cell. Force black text so it reads on light backgrounds
    // regardless of the IDE's dark theme inheriting a white foreground.
    private fun box(name: String, bg: String, border: String) =
        "<td><table border='2' cellpadding='4' cellspacing='0' bgcolor='$bg' " +
        "bordercolor='$border'><tr><td><font color='#000000'><b>$name</b></font></td></tr></table></td>"

    private fun arrow() = "<td>&nbsp;&rarr;&nbsp;</td>"

    private fun bgFor(kind: String) = when (kind) {
        "Handler"   -> "#C8E6C9"
        "Consumer"  -> "#B3E5FC"
        "Saga"      -> "#E1BEE7"
        "Validator" -> "#FFCCBC"
        else        -> "#EEEEEE"
    }

    private fun borderFor(kind: String) = when (kind) {
        "Handler"   -> "#2E7D32"
        "Consumer"  -> "#0277BD"
        "Saga"      -> "#6A1B9A"
        "Validator" -> "#BF360C"
        else        -> "#757575"
    }

    private fun placeholder() =
        "<html><body style='margin:8px;font-family:sans-serif;color:#888'>" +
        "Use <b>Alt+Enter → Preview dependency flow for 'X'…</b> on any dispatch call." +
        "</body></html>"
}
