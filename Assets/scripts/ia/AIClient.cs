using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace MikuAssistant.AI
{
    public sealed class AIClient
    {
        [Serializable]
        private class Turn
        {
            public string role;
            public string content;
        }

        [Serializable]
        private class Request
        {
            public string message;
            public List<Turn> history;
            public AIContextBuilder.Context context;
            public string[] memories;
            public bool reactions = true;
        }

        [Serializable]
        private class Response
        {
            public string reply;
            public string tone;
        }

        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false
        }) { Timeout = TimeSpan.FromSeconds(115) };

        private readonly List<Turn> history = new();

        public Task<string> SendAsync(string message, CancellationToken token,
            AIContextBuilder.Context context = null, string[] memories = null)
        {
            var json = JsonUtility.ToJson(new Request { message = message, history = history, context = context,
                memories = memories ?? Array.Empty<string>() });
            return Task.Run(() => PostAsync(json, token), token);
        }

        private static async Task<string> PostAsync(string json, CancellationToken token)
        {
            try
            {
                using var body = new StringContent(json, Encoding.UTF8, "application/json");
                using var response = await Http.PostAsync("http://127.0.0.1:17861/chat", body, token)
                    .ConfigureAwait(false);
                if ((int)response.StatusCode == 504) throw new TimeoutException();
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                throw new TimeoutException();
            }
        }

        public string Accept(string message, string json)
            => Accept(message, json, out _);

        public string Accept(string message, string json, out string tone)
        {
            tone = null;
            Response result;
            try { result = JsonUtility.FromJson<Response>(json); }
            catch (ArgumentException) { return null; }
            if (string.IsNullOrWhiteSpace(result?.reply) || result.reply.Length > 1000)
                return null;

            tone = result.tone;
            history.Add(new Turn { role = "user", content = message });
            history.Add(new Turn { role = "assistant", content = result.reply });
            int length = 0;
            foreach (var turn in history) length += turn.content.Length;
            while (history.Count > 12 || length > 4500)
            {
                length -= history[0].content.Length + history[1].content.Length;
                history.RemoveRange(0, 2);
            }
            return result.reply;
        }
    }
}
