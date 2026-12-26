using System.Text.RegularExpressions;

namespace XerifeTv.CMS.Shared.Helpers;

public static class HlsManifestHelper
{
    // Troca cada URI da playlist (segmentos, sub-playlists e chaves) pelo retorno de mapUri
    public static string RewriteUris(string manifest, Uri baseUri, Func<Uri, string> mapUri)
    {
        var lines = manifest
            .Replace("\r\n", "\n")
            .Split('\n')
            .Select(line => RewriteLine(line, baseUri, mapUri));

        return string.Join("\n", lines);
    }

    public static bool IsPlaylist(Uri uri)
        => uri.AbsolutePath.EndsWith(".m3u8", StringComparison.OrdinalIgnoreCase);

    private static string RewriteLine(string line, Uri baseUri, Func<Uri, string> mapUri)
    {
        if (string.IsNullOrWhiteSpace(line))
            return line;

        if (!line.StartsWith('#'))
            return mapUri(new Uri(baseUri, line.Trim()));

        return Regex.Replace(
            line,
            "URI=\"(?<uri>[^\"]+)\"",
            match => $"URI=\"{mapUri(new Uri(baseUri, match.Groups["uri"].Value))}\"");
    }
}
