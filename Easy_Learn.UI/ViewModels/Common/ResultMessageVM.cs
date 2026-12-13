namespace Easy_Learn.UI.ViewModels.Common
{
    /// <summary>
    /// Content of a full result page shown at the end of a flow (payment,
    /// registration, teacher request...). The shared _ResultCard view renders it.
    /// </summary>
    public class ResultMessageVM
    {
        public string Title { get; set; } = "عملیات با موفقیت انجام شد";

        public string Message { get; set; }

        public string Icon { get; set; } = "fa-circle-check";

        public bool IsSuccess { get; set; } = true;

        public string PrimaryText { get; set; }

        public string PrimaryUrl { get; set; }

        public string SecondaryText { get; set; }

        public string SecondaryUrl { get; set; }
    }
}
