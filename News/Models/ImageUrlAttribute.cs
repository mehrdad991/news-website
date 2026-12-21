using System.ComponentModel.DataAnnotations;

namespace News.Models
{
    // An article image can be an absolute http(s) URL or a local path inside
    // wwwroot such as /images/sample/technology-security.jpg. The built-in
    // [Url] attribute rejects local paths, which meant the sample articles
    // could not be edited without replacing their image first.
    public class ImageUrlAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value is not string text || string.IsNullOrWhiteSpace(text))
            {
                return true; // The image is optional.
            }

            text = text.Trim();

            // A single leading slash is a path on this site. A double slash
            // would point at another host, so it does not count as local.
            if (text.StartsWith("/") && !text.StartsWith("//"))
            {
                return !text.Contains(" ") && !text.Contains("..");
            }

            return Uri.TryCreate(text, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
