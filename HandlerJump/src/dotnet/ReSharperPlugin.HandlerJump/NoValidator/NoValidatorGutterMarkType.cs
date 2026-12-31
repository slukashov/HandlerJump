using System.Collections.Generic;
using JetBrains.Application.UI.Controls.BulbMenu.Items;
using JetBrains.ReSharper.Feature.Services.Resources;
using JetBrains.TextControl.DocumentMarkup;

namespace ReSharperPlugin.HandlerJump.NoValidator;

public sealed class NoValidatorGutterMarkType : IconGutterMarkType
{
    public NoValidatorGutterMarkType()
        : base(CodeInsightsThemedIcons.InsightIssue.Id) { }

    public override IEnumerable<BulbMenuItem> GetBulbMenuItems(IHighlighter highlighter) => [];
}
