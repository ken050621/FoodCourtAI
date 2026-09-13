using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using FoodCourt.WebAPI.Data;

namespace FoodCourt.WebAPI.Controllers
{
    [ApiController]
    [Route("api/admin/ai")]
    [Authorize(Roles = "Admin")]
    public class AdminAiController : ControllerBase
    {
        private readonly FoodCourtDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminAiController(FoodCourtDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("rules")]
        public async Task<IActionResult> GetRules()
        {
            var rules = await _context.AssociationRules
                .OrderByDescending(r => r.Lift)
                .Select(r => new {
                    id = r.RuleId,
                    antecedent = _context.MenuItems.Where(m => m.MenuItemId == r.AntecedentItemId).Select(m => m.Name).FirstOrDefault() ?? "Unknown Item",
                    consequent = _context.MenuItems.Where(m => m.MenuItemId == r.ConsequentItemId).Select(m => m.Name).FirstOrDefault() ?? "Unknown Item",
                    support = r.Support,
                    confidence = r.Confidence,
                    lift = r.Lift,
                    updatedAt = r.UpdatedAt
                })
                .ToListAsync();

            return Ok(rules);
        }

        [HttpPost("train")]
        public async Task<IActionResult> TriggerTraining()
        {
            try
            {
                // Calculate script path. Usually running from src/FoodCourt.WebAPI
                string baseDir = _env.ContentRootPath;
                string scriptPath = Path.GetFullPath(Path.Combine(baseDir, "..", "..", "scripts", "AprioriEngine", "generate_rules.py"));
                
                if (!System.IO.File.Exists(scriptPath))
                {
                    return StatusCode(500, new { message = $"Python script not found at {scriptPath}" });
                }

                var processStartInfo = new ProcessStartInfo
                {
                    FileName = "python",
                    Arguments = $"\"{scriptPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(scriptPath)
                };

                using var process = Process.Start(processStartInfo);
                if (process == null)
                    return StatusCode(500, new { message = "Failed to start python process." });

                // Wait for up to 30 seconds
                bool exited = process.WaitForExit(30000);
                if (!exited)
                {
                    process.Kill();
                    return StatusCode(504, new { message = "Training process timed out." });
                }

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                if (process.ExitCode != 0)
                {
                    return StatusCode(500, new { message = "Training script failed.", error = error, output = output });
                }

                return Ok(new { success = true, message = "Training completed successfully.", log = output });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while triggering training.", error = ex.Message });
            }
        }
    }
}
