using System.Collections.Generic;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.NoHandler;

public sealed class NoHandlerGutterMarkType : IconGutterMarkType
{
    public NoHandlerGutterMarkType()
        : base(CodeInsightsThemedIcons.InsightIssue.Id) { }

    public override IEnumerable<BulbMenuItem> GetBulbMenuItems(IHighlighter highlighter) => [];
}
