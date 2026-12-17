namespace FitnessTracker.Models;

public sealed class ValidationError(string message) : Exception(message);
