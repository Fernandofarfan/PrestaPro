using System.Threading.Tasks;
using PrestaPro.DTOs;

namespace PrestaPro.Services.Interfaces;

public interface INotificationDispatcherService
{
    Task<NotificationSummaryDto> GetNotificationSummaryAsync(int prestamistaId);
    Task<NotificationItemDto> SendNotificationAsync(int prestamistaId, SendNotificationRequestDto request);
    Task<int> DispatchAutomaticRemindersAsync(int prestamistaId);
    Task<NotificationTemplatePreviewDto> GetTemplatePreviewAsync(int prestamistaId, int dni, string tipoPlantilla, int? idCuota);
}
