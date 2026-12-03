namespace AlphaMedicalAcademy.Server.Auth;

public sealed class SmsDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);