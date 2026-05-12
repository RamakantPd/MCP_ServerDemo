using MCP_ServerDemo.DecisionMakingAgent;
using MCP_ServerDemo.GetWeatherForecast;
using MCP_ServerDemo.Prompt;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MCP_ServerDemo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserRequestController : ControllerBase
    {

        [HttpPost("query")]
        public async Task<IActionResult> Query([FromBody] UserPromptRequest request)
        {
            var result = await MappedAgent.RouteQueryAsync(request.Prompt);
            return Ok(result);
        }
    }
}
