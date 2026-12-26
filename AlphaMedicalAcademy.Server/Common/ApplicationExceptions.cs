namespace AlphaMedicalAcademy.Server.Common;

public abstract class ApplicationServiceException(string message) : Exception(message);

public sealed class BusinessRuleException(string message) : ApplicationServiceException(message);

public sealed class ResourceConflictException(string message) : ApplicationServiceException(message);

public sealed class ResourceNotFoundException(string message) : ApplicationServiceException(message);
