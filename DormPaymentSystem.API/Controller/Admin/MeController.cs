using DormPaymentSystem.Core.common;
using DormPaymentSystem.Core.Interfaces.Building;
using Microsoft.AspNetCore.Mvc;

namespace DormPaymentSystem.API.Controller.Admin
{
    // Endpoints about the logged-in staff member (Admin, Manager, Receptionist).
    // No [RequireBuilding]: the client calls this BEFORE it knows which building to send.
    public class MeController : AdminControllerBase
    {
        private readonly IBuildingMemberShipService _membershipService;

        public MeController(IBuildingMemberShipService membershipService)
        {
            _membershipService = membershipService;
        }

        // GET api/admin/me/buildings
        // The building switcher in the dashboard header uses this list.
        // The user id comes from the token, so a manager can only ever see HIS OWN buildings
        // (BuildingController's version takes an id in the URL and is Admin-only for that reason).
        [HttpGet("buildings")]
        public async Task<IActionResult> GetMyBuildings()
        {
            var buildings = await _membershipService.GetBuildingsOfUser(GetCurrentUserId());

            return Ok(new Response<IEnumerable<object>>(
                buildings.Select(b => new { b.Id, b.Code, b.Name })));
        }
    }
}
