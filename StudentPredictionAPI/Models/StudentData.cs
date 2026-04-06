using Microsoft.ML.Data;

namespace StudentPredictionAPI.Models
{
    public class StudentData
    {
        [LoadColumn(0)]
        public float StudyHours { get; set; }

        [LoadColumn(1)]
        public float Attendance { get; set; }

        [LoadColumn(2)]
        public float PreviousMarks { get; set; }

        [LoadColumn(3)]
        public float SleepHours { get; set; }

        [LoadColumn(4)]
        public float FinalScore { get; set; } // label
    }
}