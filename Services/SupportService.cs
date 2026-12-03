using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SantexnikaSRM.Services
{
    internal sealed class SupportService
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
        private readonly ActivationService _activation = new ActivationService();

        public async Task<List<SupportTicket>> GetTicketsAsync(CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            var result = await SendAsync<SupportListResponse<SupportTicket>>(activation, "list",
                new { activation.LicenseKey, activation.DeviceId }, cancellationToken);
            return result.Items ?? throw new InvalidOperationException("Server murojaatlar ro'yxatini qaytarmadi.");
        }

        public async Task<SupportThread> GetMessagesAsync(long id, CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            var result = await SendAsync<SupportThread>(activation, $"{id}/messages",
                new { activation.LicenseKey, activation.DeviceId }, cancellationToken);
            if (result.Items == null || result.Attachments == null)
                throw new InvalidOperationException("Server yozishmalarni to'liq qaytarmadi.");
            return result;
        }

        public async Task<SupportCreateResponse> CreateAsync(string category, string priority, string subject, string authorName,
            string body, CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            var result = await SendAsync<SupportCreateResponse>(activation, "create",
                new { activation.LicenseKey, activation.DeviceId, category, priority, subject, authorName, body },
                cancellationToken);
            if (result.Id <= 0 || result.MessageId <= 0)
                throw new InvalidOperationException("Server murojaat yoki xabar raqamini qaytarmadi.");
            return result;
        }

        public async Task ReplyAsync(long id, string authorName, string body, CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            await SendAsync<SupportResponse>(activation, $"{id}/reply",
                new { activation.LicenseKey, activation.DeviceId, authorName, body }, cancellationToken);
        }

        public async Task SetStateAsync(long id, bool close, string password, CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            await SendAsync<SupportResponse>(activation, $"{id}/state",
                new { activation.LicenseKey, activation.DeviceId, action = close ? "close" : "reopen", password },
                cancellationToken);
        }

        public async Task UploadImageAsync(long ticketId, long messageId, string path, CancellationToken cancellationToken)
        {
            const int maxBytes = 15 * 1024 * 1024;
            var info = new FileInfo(path);
            if (info.Length is 0 or > maxBytes)
                throw new InvalidOperationException("Rasm hajmi 15 MiB dan oshmasligi va bo'sh bo'lmasligi kerak.");
            await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            if (file.Length is 0 or > maxBytes)
                throw new InvalidOperationException("Rasm hajmi 15 MiB dan oshmasligi va bo'sh bo'lmasligi kerak.");
            var data = new byte[(int)file.Length];
            await file.ReadExactlyAsync(data, cancellationToken);
            if (file.Length != data.Length)
                throw new InvalidOperationException("Rasm o'zgardi. Uni qayta tanlang.");
            LocalActivationRecord activation = GetActivation();
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"{activation.ServerUrl.TrimEnd('/')}/api/client/support/{ticketId}/messages/{messageId}/attachment");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", activation.Token);
            request.Headers.Add("X-Support-License", activation.LicenseKey);
            request.Headers.Add("X-Support-Device", activation.DeviceId);
            request.Headers.Add("X-Support-File-Name", Uri.EscapeDataString(info.Name));
            request.Content = new ByteArrayContent(data);
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            using var response = await Http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string message = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.BadRequest => "Rasm noto'g'ri, hajmi 15 MiB dan yoki o'lchami 40 million pikseldan oshgan.",
                    System.Net.HttpStatusCode.Unauthorized => "Litsenziya yoki qurilmaga ruxsat berilmadi.",
                    System.Net.HttpStatusCode.NotFound => "Murojaat topilmadi yoki yopilgan.",
                    _ => $"Rasmni yuborishda server xatosi: {(int)response.StatusCode}."
                };
                throw new InvalidOperationException(message);
            }
        }

        public async Task DownloadImageAsync(long attachmentId, string path, CancellationToken cancellationToken)
        {
            LocalActivationRecord activation = GetActivation();
            using var request = ActivationService.CreateAuthorizedJsonRequest(HttpMethod.Post,
                $"{activation.ServerUrl.TrimEnd('/')}/api/client/support/attachment/{attachmentId}",
                activation.Token, new { activation.LicenseKey, activation.DeviceId });
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"Rasmni olishda server xatosi: {(int)response.StatusCode}.");
            const int maxBytes = 15 * 1024 * 1024;
            if (response.Content.Headers.ContentLength is > maxBytes or 0)
                throw new InvalidOperationException("Serverdan noto'g'ri hajmli rasm olindi.");
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > maxBytes)
                    throw new InvalidOperationException("Serverdan noto'g'ri hajmli rasm olindi.");
                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
            if (buffer.Length == 0)
                throw new InvalidOperationException("Server bo'sh rasm qaytardi.");
            await File.WriteAllBytesAsync(path, buffer.ToArray(), cancellationToken);
        }

        private LocalActivationRecord GetActivation()
        {
            if (!_activation.TryGetValidLocalActivation(out LocalActivationRecord? activation, out string message) ||
                activation == null)
                throw new InvalidOperationException($"Litsenziyani tekshirib bo'lmadi: {message}");
            if (!Uri.TryCreate(activation.ServerUrl, UriKind.Absolute, out Uri? server) ||
                server.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("Ma'lumotlarni himoyalash uchun server manzili HTTPS bo'lishi kerak.");
            return activation;
        }

        private static async Task<T> SendAsync<T>(LocalActivationRecord activation, string path, object payload,
            CancellationToken cancellationToken) where T : SupportResponse
        {
            string url = $"{activation.ServerUrl.TrimEnd('/')}/api/client/support/{path}";
            using var request = ActivationService.CreateAuthorizedJsonRequest(HttpMethod.Post, url, activation.Token, payload);
            using var response = await Http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string message = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Unauthorized => "Litsenziya yoki qurilmaga ruxsat berilmadi.",
                    System.Net.HttpStatusCode.NotFound => path == "list"
                        ? "Qo'llab-quvvatlash xizmati serverda topilmadi. Administratorga murojaat qiling."
                        : "Murojaat topilmadi yoki yopilgan.",
                    System.Net.HttpStatusCode.BadRequest => "Kiritilgan ma'lumotlarni tekshiring.",
                    System.Net.HttpStatusCode.Forbidden => "Tasdiqlash paroli noto'g'ri.",
                    System.Net.HttpStatusCode.Conflict => "Tasdiqlash paroli o'rnatilmagan. Qo'llab-quvvatlashga murojaat qiling.",
                    System.Net.HttpStatusCode.TooManyRequests => "Urinishlar chegaralandi. 15 daqiqadan keyin qayta urinib ko'ring.",
                    _ => $"Server xatolik qaytardi: {(int)response.StatusCode}."
                };
                throw new InvalidOperationException(message);
            }
            T? result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
            if (result == null || !result.Ok)
                throw new InvalidOperationException("Serverdan noto'g'ri javob olindi.");
            return result;
        }
    }

    internal class SupportResponse
    {
        public bool Ok { get; set; }
    }

    internal sealed class SupportListResponse<T> : SupportResponse
    {
        public List<T>? Items { get; set; }
    }

    internal sealed class SupportCreateResponse : SupportResponse
    {
        public long Id { get; set; }
        public long MessageId { get; set; }
    }

    internal sealed class SupportThread : SupportResponse
    {
        public List<SupportMessage>? Items { get; set; }
        public List<SupportAttachment>? Attachments { get; set; }
    }

    internal sealed class SupportTicket
    {
        public long Id { get; set; }
        public string Category { get; set; } = "";
        public string Priority { get; set; } = "";
        public string Subject { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public override string ToString() => $"#{Id}  {Subject}  ({(ClosedAt.HasValue ? "Yopilgan" : "Ochiq")})";
    }

    internal sealed class SupportMessage
    {
        public long Id { get; set; }
        public string AuthorKind { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public string Body { get; set; } = "";
        public DateTime CreatedAt { get; set; }
    }

    internal sealed class SupportAttachment
    {
        public long Id { get; set; }
        public long MessageId { get; set; }
        public string FileName { get; set; } = "";
        public override string ToString() => FileName;
    }
}
