using System.Net.Http;

namespace HTMLToQPDF.Utils
{
    internal static class ImgUtils
    {
        // Ein gemeinsamer HttpClient mit Timeout: ein toter Link darf die PDF-Erzeugung nicht ewig blockieren.
        private static readonly HttpClient httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public static byte[]? GetImgBySrc(string src)
        {
            try
            {
                if (src.Contains("base64"))
                {
                    var base64 = src.Substring(src.IndexOf("base64,") + "base64,".Length);
                    return Convert.FromBase64String(base64);
                }
                if (!Uri.TryCreate(src, UriKind.Absolute, out var uri) ||
                    (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    return null; // nur http(s); keine lokalen Dateien/anderen Schemata
                }
                using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                using var response = httpClient.Send(request); // synchron: der Aufrufer (Layout) ist nicht asynchron
                if (!response.IsSuccessStatusCode) return null;
                using var stream = response.Content.ReadAsStream();
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                return memory.ToArray();
            }
            catch
            {
                return null;
            }
        }
    }
}