using System.Threading.Tasks;
using TuCredito.DTOs;

namespace TuCredito.Services.Interfaces;

public interface INotificationDispatcherService
{
    Task<NotificationSummaryDto> GetNotificationSummaryAsync(int prestamistaId);
    Task<NotificationItemDto> SendNotificationAsync(int prestamistaId, SendNotificationRequestDto request);
    Task<int> DispatchAutomaticRemindersAsync();
    Task<NotificationTemplatePreviewDto> GetTemplatePreviewAsync(int prestamistaId, int dni, string tipoPlantilla, int? idCuota);
}
