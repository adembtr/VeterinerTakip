using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace VeterinerTakip.TagHelpers;

// <vt-icon name="calendar-days" class="..." /> -> wwwroot/img/icons.svg içindeki Lucide simgesini çizer.
// Simgeler süs amaçlıdır (aria-hidden); anlam taşıyorsa label="..." verilir.
[HtmlTargetElement("vt-icon", TagStructure = TagStructure.WithoutEndTag)]
public class IconTagHelper : TagHelper
{
    private const string SpritePath = "/img/icons.svg";
    private readonly IFileVersionProvider _versions;

    public IconTagHelper(IFileVersionProvider versions)
    {
        _versions = versions;
    }

    public string Name { get; set; } = string.Empty;
    public string? Class { get; set; }
    public string? Label { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var pathBase = ViewContext.HttpContext.Request.PathBase;
        var href = _versions.AddFileVersionToPath(pathBase, pathBase + SpritePath) + "#" + Name;

        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(Class) ? "vt-icon" : "vt-icon " + Class);
        output.Attributes.SetAttribute("focusable", "false");
        if (string.IsNullOrEmpty(Label))
        {
            output.Attributes.SetAttribute("aria-hidden", "true");
        }
        else
        {
            output.Attributes.SetAttribute("role", "img");
            output.Attributes.SetAttribute("aria-label", Label);
        }
        output.Content.SetHtmlContent($"<use href=\"{System.Net.WebUtility.HtmlEncode(href)}\"></use>");
    }
}
