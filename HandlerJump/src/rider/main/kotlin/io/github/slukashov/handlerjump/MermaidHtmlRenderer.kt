package io.github.slukashov.handlerjump

import com.intellij.ide.BrowserUtil
import java.io.File

/** Writes mermaid content to an HTML file and opens it in the system browser. */
object MermaidHtmlRenderer {

    private val htmlFile = File(System.getProperty("java.io.tmpdir"), "handlerjump-graph.html")

    fun openInBrowser(mmdContent: String) {
        htmlFile.writeText(buildHtml(mmdContent))
        BrowserUtil.browse(htmlFile.toURI())
    }

    private fun buildHtml(mmdContent: String): String = """
<!DOCTYPE html>
<html>
<head>
  <meta charset="UTF-8">
  <title>HandlerJump — Dependency Graph</title>
  <style>
    body { font-family: sans-serif; margin: 16px; background: #fff; }
    .mermaid { max-width: 100%; overflow-x: auto; }
  </style>
</head>
<body>
  <pre class="mermaid">
${mmdContent.trim()}
  </pre>
  <script type="module">
    import mermaid from 'https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs';
    mermaid.initialize({ startOnLoad: true, theme: 'default' });
  </script>
</body>
</html>
""".trimIndent()
}
