using System.Collections.Generic;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.DeadHandler;

public sealed class DeadHandlerGutterMarkType : IconGutterMarkType
{
    public DeadHandlerGutterMarkType()
        : base(CodeInsightsThemedIcons.InsightIssue.Id) { }

    public override IEnumerable<BulbMenuItem> GetBulbMenuItems(IHighlighter highlighter) => [];
}
