using Microsoft.ML.Data;

namespace StudentPredictionAPI.Models
{
    public class StudentPrediction
    {
        [ColumnName("Score")]
        public float PredictedScore { get; set; }
    }
}