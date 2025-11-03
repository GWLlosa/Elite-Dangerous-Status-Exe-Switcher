using StateStub.Core;

internal static class Program
{
    static int Main(string[] args)
    {
        StateRunner.Run("FsdCharging");
        return 0;
    }
}