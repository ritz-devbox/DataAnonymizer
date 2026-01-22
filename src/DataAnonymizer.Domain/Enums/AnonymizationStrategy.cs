namespace DataAnonymizer.Domain.Enums;

public enum AnonymizationStrategy
{
    None = 0,
    Tokenization = 1,
    Hashing = 2,
    Redaction = 3,
    NoiseInjection = 4
}
