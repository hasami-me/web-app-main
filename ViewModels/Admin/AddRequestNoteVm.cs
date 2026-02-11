using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.ViewModels.Admin
{
    public class AddRequestNoteVm
    {
        [Required, MinLength(2)]
        public string Message { get; set; } = "";
    }
}
