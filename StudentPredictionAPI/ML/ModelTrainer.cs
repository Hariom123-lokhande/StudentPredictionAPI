using Microsoft.ML;
using Serilog;
using StudentPredictionAPI.Models;

namespace StudentPredictionAPI.ML
{
    public class ModelTrainer
    {
        private readonly MLContext _mlContext;

        public ModelTrainer()
        {
            _mlContext = new MLContext(seed: 42);
        }

        public void TrainAndSave(string dataPath, string modelPath)
        {
            try
            {
                // 📥 Load data
                Log.Information("Loading training data from {DataPath}", dataPath);
                var data = _mlContext.Data.LoadFromTextFile<StudentData>(
                    path: dataPath,
                    hasHeader: true,
                    separatorChar: ',');

                // 🔀 Split data
                Log.Information("Splitting data (80/20 train/test)");
                var split = _mlContext.Data.TrainTestSplit(data, testFraction: 0.2);

                // ⚙️ Pipeline (SDCA)
                Log.Information("Building ML pipeline with SDCA trainer");
                var pipeline = _mlContext.Transforms
                    .Concatenate("Features",
                        nameof(StudentData.StudyHours),
                        nameof(StudentData.Attendance),
                        nameof(StudentData.PreviousMarks),
                        nameof(StudentData.SleepHours))
                    .Append(_mlContext.Regression.Trainers.Sdca(labelColumnName: "FinalScore", maximumNumberOfIterations: 100));

                // 🧠 Train
                Log.Information("Training model...");
                var model = pipeline.Fit(split.TrainSet);

                // 📊 Evaluate
                var predictions = model.Transform(split.TestSet);
                var metrics = _mlContext.Regression.Evaluate(predictions, labelColumnName: "FinalScore");

                Log.Information("Model evaluation — R² Score: {RSquared:0.##}, RMSE: {RMSE:0.##}",
                    metrics.RSquared, metrics.RootMeanSquaredError);

                if (metrics.RSquared < 0.5)
                    Log.Warning("Low R² score ({RSquared:0.##}). Model quality may be insufficient", metrics.RSquared);

                // 💾 Save the Model
                _mlContext.Model.Save(model, data.Schema, modelPath);
                Log.Information("Model successfully saved to {ModelPath}", modelPath);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Model training failed");
                throw;
            }
        }
    }
}