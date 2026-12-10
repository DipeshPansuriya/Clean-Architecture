using Application_Core;
using Application_Core.Security;
using Microsoft.AspNetCore.Http;
using System.Text;

namespace Application_Infrastructure
{
    public class RequestResponseLoggingMiddleware
    {
        /// <summary>Longest request or response text stored in the log DB; the rest is cut and marked.</summary>
        public const int MaxLoggedChars = 64 * 1024;

        private const string TruncatedMarker = "...[truncated]";

        private readonly RequestDelegate _next;

        public RequestResponseLoggingMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, IResponse_Request response_request)
        {
            string request = await FormatRequest(context.Request);
            string Scheme = context.Request.Scheme;
            string Host = context.Request.Host + context.Request.Path;
            string QueryString = context.Request.QueryString.ToString();
            string? userId = context.User?.FindFirst(AppClaims.UserId)?.Value;

            int requestid = await response_request.RequestSaveAsync(Scheme, Host, QueryString, userId!, request);

            //Copy a pointer to the original response body stream
            Stream originalBodyStream = context.Response.Body;

            using (MemoryStream responseBody = new MemoryStream())
            {
                context.Response.Body = responseBody;
                try
                {
                    await _next(context);

                    string response = await FormatResponse(context.Response);
                    await response_request.ResponseSaveAsync(userId!, response, requestid);
                    await responseBody.CopyToAsync(originalBodyStream);
                }
                finally
                {
                    context.Response.Body = originalBodyStream;
                }
            }
        }

        // Reads at most MaxLoggedChars characters; works for chunked bodies (no Content-Length) and leaves the stream at 0 for the app.
        private static async Task<string> FormatRequest(HttpRequest request)
        {
            request.EnableBuffering();
            string text = await ReadBounded(request.Body);
            request.Body.Position = 0;
            return text;
        }

        private static async Task<string> FormatResponse(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            string text = await ReadBounded(response.Body);
            response.Body.Seek(0, SeekOrigin.Begin);
            return text;
        }

        private static async Task<string> ReadBounded(Stream stream)
        {
            using StreamReader reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);
            char[] buffer = new char[MaxLoggedChars + 1];
            int total = 0;
            while (total < buffer.Length)
            {
                int read = await reader.ReadAsync(buffer, total, buffer.Length - total);
                if (read == 0)
                {
                    break;
                }
                total += read;
            }
            return total > MaxLoggedChars ? new string(buffer, 0, MaxLoggedChars) + TruncatedMarker : new string(buffer, 0, total);
        }
    }
}
