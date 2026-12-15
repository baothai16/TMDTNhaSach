using Microsoft.AspNetCore.Razor.TagHelpers;

namespace NhaSach.TagHelpers;

/// <summary>
/// Hiển thị icon Lucide từ sprite wwwroot/lib/lucide/icons.svg.
/// Cách dùng: &lt;icon name="search" /&gt; hoặc &lt;icon name="trash-2" label="Xóa" /&gt;.
/// Không có label → icon trang trí, ẩn khỏi trình đọc màn hình.
/// </summary>
[HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]
public class IconTagHelper : TagHelper
{
    public const string SpritePath = "/lib/lucide/icons.svg";

    public string Name { get; set; } = "";

    /// <summary>Nhãn cho trình đọc màn hình khi icon đứng một mình (nút chỉ có icon).</summary>
    public string? Label { get; set; }

    public int Size { get; set; } = 16;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var extraClass = output.Attributes["class"]?.Value?.ToString();
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", string.IsNullOrEmpty(extraClass) ? "icon" : "icon " + extraClass);
        output.Attributes.SetAttribute("width", Size);
        output.Attributes.SetAttribute("height", Size);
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

        output.Content.SetHtmlContent($"<use href=\"{SpritePath}#{Name}\"></use>");
    }
}
