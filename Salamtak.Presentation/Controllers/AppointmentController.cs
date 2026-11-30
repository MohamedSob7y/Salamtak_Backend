
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Salamtak.services.Abstractions.Interfaces_Services;
using Salamtak.Shared.Constants;
using Salamtak.Shared.DTOs.Appointments;
using Salamtak.Shared.Pagination;
using Salamtak.Web.Api.Controllers;

namespace Salamtak.Presentation.Controllers
{
    [Route("api/appointments")]
    [ApiController]
    [Authorize]
    public class AppointmentController : BaseApiController
    {
        private readonly IAppointmentService _appointmentService;

        public AppointmentController(
            IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpPost]
        [Authorize(Roles = Roles.Patient)]
        [EnableRateLimiting("PatientWrite")]
        public async Task<IActionResult> BookAppointment(
            [FromBody] BookAppointmentDto dto,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .BookAppointmentAsync(
                    GetCurrentUserId(),
                    dto,
                    cancellationToken);

            return Ok(response);
        }

        [HttpPut("cancel")]
        [Authorize(Roles = Roles.Patient + "," + Roles.Doctor)]
        public async Task<IActionResult> CancelAppointment(
            [FromBody] CancelAppointmentDto dto,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .CancelAppointmentAsync(
                    GetCurrentUserId(),
                    dto,
                    cancellationToken);

            return Ok(response);
        }

        [HttpPut("complete")]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> CompleteAppointment(
      [FromBody] CompleteAppointmentDto dto,
      CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .CompleteAppointmentAsync(
                    GetCurrentUserId(),
                    dto,
                    cancellationToken);

            return Ok(response);
        }

        [HttpGet("{appointmentId:guid}")]
        [Authorize(Roles = Roles.Patient + "," + Roles.Doctor)]
        public async Task<IActionResult> GetAppointmentById(
            Guid appointmentId,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .GetByIdAsync(
                    GetCurrentUserId(),
                    appointmentId,
                    cancellationToken);

            return Ok(response);
        }

        [HttpGet("patient/me")]
        [Authorize(Roles = Roles.Patient)]
        public async Task<IActionResult> GetMyPatientAppointments(
            [FromQuery] PaginationParameters pagination,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .GetPatientAppointmentsAsync(
                    GetCurrentUserId(),
                    pagination,
                    cancellationToken);

            return Ok(response);
        }

        [HttpGet("doctor/me")]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> GetMyDoctorAppointments(
            [FromQuery] PaginationParameters pagination,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .GetDoctorAppointmentsAsync(
                    GetCurrentUserId(),
                    pagination,
                    cancellationToken);

            return Ok(response);
        }

        [HttpPut("{appointmentId:guid}/confirm")]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> ConfirmAppointment(
            Guid appointmentId,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .ConfirmAppointmentAsync(
                    GetCurrentUserId(),
                    appointmentId,
                    cancellationToken);

            return Ok(response);
        }

        [HttpPut("{appointmentId:guid}/no-show")]
        [Authorize(Roles = Roles.Doctor)]
        public async Task<IActionResult> MarkAsNoShow(
            Guid appointmentId,
            CancellationToken cancellationToken)
        {
            var response = await _appointmentService
                .MarkAsNoShowAsync(
                    GetCurrentUserId(),
                    appointmentId,
                    cancellationToken);

            return Ok(response);
        }
    }
}
