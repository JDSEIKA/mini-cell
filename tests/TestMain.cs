using System;
using CalcRapido;

public static class TestMain
{
    public static int Main(string[] args)
    {
        TestCulture.Set();
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        return SelfTest.Run(args != null && args.Length > 0 ? args[0] : null);
    }
}
