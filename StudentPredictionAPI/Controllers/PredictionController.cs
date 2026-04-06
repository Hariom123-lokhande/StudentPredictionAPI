using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.ML;
using Microsoft.Extensions.Logging;
using StudentPredictionAPI.Models;
using Microsoft.AspNetCore.Authorization;

namespace StudentPredictionAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PredictionController : Controller
    {
        private readonly PredictionEnginePool<StudentData, StudentPrediction> _predictionEnginePool;
        private readonly ILogger<PredictionController> _logger;

        public PredictionController(
            PredictionEnginePool<StudentData, StudentPrediction> predictionEnginePool,
            ILogger<PredictionController> logger)
        {
            _predictionEnginePool = predictionEnginePool;
            _logger = logger;
        }

        [Authorize]
        [HttpGet("/[controller]")] // MVC View Route
        [ApiExplorerSettings(IgnoreApi = true)] // Hide View from Swagger but keep API
        public IActionResult Index() => View();

        // 🔥 API: api/Prediction/PredictScore
        [Authorize] 
        [HttpPost("PredictScore")]
        public IActionResult PredictScore([FromBody] StudentInputDto input)
        {
            _logger.LogInformation("Prediction API called from {RemoteIp}", HttpContext.Connection.RemoteIpAddress);

            if (input == null)
            {
                _logger.LogWarning("Null input received — returning 400 BadRequest");
                return BadRequest("Invalid input");
            }

            // Validate input ranges
            if (input.StudyHours < 0 || input.Attendance < 0 || input.PreviousMarks < 0 || input.SleepHours < 0)
            {
                return BadRequest("Input values cannot be negative");
            }

            try
            {
                var studentData = new StudentData
                {
                    StudyHours = input.StudyHours,
                    Attendance = input.Attendance,
                    PreviousMarks = input.PreviousMarks,
                    SleepHours = input.SleepHours
                };

                var prediction = _predictionEnginePool.Predict(studentData);
                var score = prediction.PredictedScore;

                // Clamp score between 0 and 100 for safety
                score = Math.Max(0, Math.Min(100, score));

                var result = new
                {
                    PredictedScore = Math.Round(score, 2),
                    Status = score < 50 ? "At Risk" : "Safe"
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Prediction failed");
                return StatusCode(500, "Internal server error");
            }
        }
    }
}