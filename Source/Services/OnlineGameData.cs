using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace RATools.Services
{
    /// <summary>
    /// Locates the RACache\Data directory for a game, downloading the code notes and published assets from
    /// retroachievements.org when no emulator directory has them. This lets RATools be used without an
    /// RAIntegration-based emulator (i.e. with PCSX2, DuckStation, RetroArch, etc).
    /// </summary>
    public static class OnlineGameData
    {
        private const string DoRequestUrl = "https://retroachievements.org/dorequest.php";

        private static readonly Lazy<HttpClient> _client = new Lazy<HttpClient>(() =>
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(RAWebCache.Instance.UserAgent);
            return client;
        });

        /// <summary>
        /// Gets the directory where downloaded game data is stored.
        /// </summary>
        public static string CacheDirectory
        {
            get
            {
                var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
                return Path.Combine(root, "RATools", "RACache", "Data");
            }
        }

        /// <summary>
        /// Finds the RACache\Data directory containing the code notes for <paramref name="gameId"/>. Emulator directories
        /// are checked first. If none of them have the game, the data is downloaded into <see cref="CacheDirectory"/>.
        /// </summary>
        /// <returns>The directory, or <c>null</c> if the notes could not be found or downloaded.</returns>
        public static string FindDataDirectory(ISettings settings, int gameId, out string error)
        {
            error = null;

            foreach (var directory in settings.EmulatorDirectories)
            {
                var dataDirectory = Path.Combine(directory, "RACache", "Data");
                if (File.Exists(Path.Combine(dataDirectory, gameId + "-Notes.json")) ||
                    File.Exists(Path.Combine(dataDirectory, gameId + "-Notes2.txt")))
                {
                    return dataDirectory;
                }
            }

            var cacheDirectory = CacheDirectory;
            error = Download(settings, gameId, cacheDirectory);

            // if the download failed, fall back to whatever was downloaded previously
            if (File.Exists(Path.Combine(cacheDirectory, gameId + "-Notes.json")))
                return cacheDirectory;

            return null;
        }

        /// <summary>
        /// Downloads the code notes and (if signed in) the published assets for a game.
        /// </summary>
        /// <returns><c>null</c> on success, otherwise a description of the failure.</returns>
        public static string Download(ISettings settings, int gameId, string directory)
        {
            Directory.CreateDirectory(directory);

            JsonElement response;
            var error = DoRequest(new Dictionary<string, string> { ["r"] = "codenotes2", ["g"] = gameId.ToString() }, out response);
            if (error != null)
                return error;

            // RAIntegration stores the bare array of notes
            File.WriteAllText(Path.Combine(directory, gameId + "-Notes.json"), response.GetProperty("CodeNotes").GetRawText());

            // achievement logic is only provided to authenticated clients. without it, the Web API can still provide
            // the game's title (it only returns hashes for the achievement logic)
            if (String.IsNullOrEmpty(settings.DoRequestToken))
            {
                var gameFile = Path.Combine(directory, gameId + ".json");
                if (!File.Exists(gameFile))
                {
                    var game = RAWebCache.Instance.GetGameJson(gameId);
                    if (game != null)
                    {
                        File.WriteAllText(gameFile, JsonSerializer.Serialize(new Dictionary<string, object>
                        {
                            ["ID"] = gameId,
                            ["Title"] = game.GetField("Title").StringValue,
                            ["ConsoleID"] = game.GetField("ConsoleID").IntegerValue.GetValueOrDefault(),
                            ["ImageIconUrl"] = game.GetField("ImageIcon").StringValue,
                        }));
                    }
                }

                return null;
            }

            error = DoRequest(new Dictionary<string, string>
            {
                ["r"] = "patch",
                ["u"] = settings.UserName,
                ["t"] = settings.DoRequestToken,
                ["g"] = gameId.ToString(),
            }, out response);
            if (error != null)
                return "Could not download achievements: " + error;

            File.WriteAllText(Path.Combine(directory, gameId + ".json"), response.GetProperty("PatchData").GetRawText());
            return null;
        }

        /// <summary>
        /// Exchanges a user name and password for the token used to download achievement data.
        /// </summary>
        /// <returns><c>null</c> on success, otherwise a description of the failure.</returns>
        public static string Login(string userName, string password, out string user, out string token)
        {
            user = token = null;

            JsonElement response;
            var error = DoRequest(new Dictionary<string, string> { ["r"] = "login2", ["u"] = userName, ["p"] = password }, out response);
            if (error != null)
                return error;

            user = response.GetProperty("User").GetString();
            token = response.GetProperty("Token").GetString();
            return null;
        }

        private static string DoRequest(Dictionary<string, string> parameters, out JsonElement response)
        {
            response = default;

            try
            {
                // POST so the password/token doesn't end up in any URL logs
                using (var content = new FormUrlEncodedContent(parameters))
                using (var message = _client.Value.PostAsync(DoRequestUrl, content).GetAwaiter().GetResult())
                {
                    var body = message.Content.ReadAsStringAsync().GetAwaiter().GetResult();

                    JsonElement json;
                    try
                    {
                        json = JsonDocument.Parse(body).RootElement;
                    }
                    catch (JsonException)
                    {
                        return String.Format("Unexpected response from server ({0})", (int)message.StatusCode);
                    }

                    JsonElement success;
                    if (json.ValueKind != JsonValueKind.Object || !json.TryGetProperty("Success", out success) || !success.GetBoolean())
                    {
                        JsonElement errorMessage;
                        if (json.ValueKind == JsonValueKind.Object && json.TryGetProperty("Error", out errorMessage))
                            return errorMessage.GetString();

                        return String.Format("Request failed ({0})", (int)message.StatusCode);
                    }

                    response = json;
                    return null;
                }
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                return "Could not connect to retroachievements.org: " + ex.Message;
            }
        }
    }
}
