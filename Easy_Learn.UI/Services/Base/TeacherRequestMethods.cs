namespace Easy_Learn.UI.Services.Base
{
    public partial interface IClient
    {
        /// <summary>رد درخواست تدریس با دلیل.</summary>
        System.Threading.Tasks.Task<Response> RejectRequestForTeacherAsync(int id, string reason);
    }

    public partial class Client : IClient
    {
        public virtual async System.Threading.Tasks.Task<Response> RejectRequestForTeacherAsync(int id, string reason)
        {
            var response = await _httpClient.PostAsync(
                $"api/Teacher/RejectRequestForTeacher/{id}?reason={Uri.EscapeDataString(reason)}", content: null);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return Newtonsoft.Json.JsonConvert.DeserializeObject<Response>(json, _settings.Value)
                ?? new Response();
        }
    }
}
