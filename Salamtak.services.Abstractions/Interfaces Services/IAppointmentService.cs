
using Salamtak.Shared.DTOs.Appointments;
using Salamtak.Shared.Pagination;
using Salamtak.Shared.Responses;

namespace Salamtak.services.Abstractions.Interfaces_Services
{
    public interface IAppointmentService
    {
        Task<ApiResponse> ConfirmAppointmentAsync(
            Guid doctorUserId,
            Guid appointmentId,
            CancellationToken cancellationToken = default);

        Task<ApiResponse> MarkAsNoShowAsync(
            Guid doctorUserId,
            Guid appointmentId,
            CancellationToken cancellationToken = default);

        Task<ApiResponse<AppointmentDto>> BookAppointmentAsync(
            Guid patientUserId,
            BookAppointmentDto dto,
            CancellationToken cancellationToken = default);

        Task<ApiResponse> CancelAppointmentAsync(
            Guid currentUserId,
            CancelAppointmentDto dto,
            CancellationToken cancellationToken = default);

        Task<ApiResponse> CompleteAppointmentAsync(Guid doctorUserId,CompleteAppointmentDto dto,CancellationToken cancellationToken = default);

        Task<ApiResponse<AppointmentDetailsDto>> GetByIdAsync(
            Guid currentUserId,
            Guid appointmentId,
            CancellationToken cancellationToken = default);

        Task<ApiResponse<PaginatedResult<PatientAppointmentDto>>>
            GetPatientAppointmentsAsync(
                Guid patientUserId,
                PaginationParameters pagination,
                CancellationToken cancellationToken = default);

        Task<ApiResponse<PaginatedResult<DoctorAppointmentDto>>>
            GetDoctorAppointmentsAsync(
                Guid doctorUserId,
                PaginationParameters pagination,
                CancellationToken cancellationToken = default);

        Task<int> CancelExpiredPendingAppointmentsAsync();
    }
}
