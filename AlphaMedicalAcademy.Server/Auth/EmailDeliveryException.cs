namespace AlphaMedicalAcademy.Server.Auth;

public sealed class EmailDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);
