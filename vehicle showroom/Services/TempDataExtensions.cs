using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace vehicle_showroom.Services
{
    /// <summary>One-shot flash messages rendered as toasts by both layouts.</summary>
    public static class TempDataExtensions
    {
        public const string SuccessKey = "Toast.Success";
        public const string ErrorKey = "Toast.Error";
        public const string InfoKey = "Toast.Info";

        public static void Success(this ITempDataDictionary tempData, string message) => tempData[SuccessKey] = message;

        public static void Error(this ITempDataDictionary tempData, string message) => tempData[ErrorKey] = message;

        public static void Info(this ITempDataDictionary tempData, string message) => tempData[InfoKey] = message;

        public static void Result(this ITempDataDictionary tempData, OperationResult result)
        {
            if (result.Succeeded)
            {
                tempData.Success(result.Message);
            }
            else
            {
                tempData.Error(result.Message);
            }
        }
    }
}
