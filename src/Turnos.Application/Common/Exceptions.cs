namespace Turnos.Application.Common;

public class NotFoundException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class ForbiddenException(string message = "No tenés permiso para realizar esta acción.") : Exception(message);
