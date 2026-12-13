using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using YurtDestek.Business.Services;

namespace YurtDestek.API.Controllers;

[ApiController]
[Route("api/test-sms")]
[Authorize(Roles = "Yonetici")]
public class TestSmsController : ControllerBase
{
    private readonly TestSmsService _smsService;
    private readonly IWebHostEnvironment _environment;

    public TestSmsController(
        TestSmsService smsService,
        IWebHostEnvironment environment)
    {
        _smsService = smsService;
        _environment = environment;
    }

    [HttpGet]
    public IActionResult Listele()
    {
        var ip = HttpContext.Connection.RemoteIpAddress;

        if (!_environment.IsDevelopment() ||
            ip == null ||
            !IPAddress.IsLoopback(ip))
        {
            return NotFound();
        }

        Response.Headers["Cache-Control"] = "no-store";

        return Ok(
            _smsService.MesajlariGetir()
                .OrderByDescending(x => x.GonderimTarihi));
    }
}