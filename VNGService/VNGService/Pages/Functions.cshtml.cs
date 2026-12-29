using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Globalization;

namespace VNGService.Pages
{
    [IgnoreAntiforgeryToken]
    public class FunctionsModel : PageModel
    {
        private readonly ILogger<FunctionsModel> _logger;

        public FunctionsModel(ILogger<FunctionsModel> logger)
        {
            _logger = logger;
        }

        public void OnGet()
        {
        }

        public IActionResult OnPostGetBBLRequirement(
            [FromForm] string? table,
            [FromForm] string? function,
            [FromForm] string? date)
        {
            if (string.IsNullOrWhiteSpace(table) || string.IsNullOrWhiteSpace(function))
            {
                return BadRequest(new { error = "'table' and 'function' are required." });
            }

            if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                return BadRequest(new { error = "'date' must be in yyyy-MM-dd format." });
            }

            // #bbl - placeholder values
            double? value = (table, function) switch
            {
                ("4.24", "heightDifferenceMeans") => 100,
                ("4.49", "maximumCompartmentArea") => 100,
                ("4.49", "minimumWBDBO") => 60,
                ("4.176", "clearWidth" or "clearHeight" or "liftDimensions" or "spacesToReach" or "heightDifferenceMeans") => 10,
                ("4.148B", "averageU" or "maximumU") => 10,
                _ => null
            };

            _logger.LogInformation("Retrieved BBL Requirement: '{Table}:{Function}:{Date}' = '{Value}'", table, function, date, value);

            if (value == null)
            {
                return NotFound(new { error = "BBL requirement not found." });
            }

            return new JsonResult(new { value });
        }
    }
}