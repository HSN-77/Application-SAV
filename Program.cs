namespace SAV
{
    internal static class Program
    {
        
        [STAThread]
        static void Main()
        {
            
            ApplicationConfiguration.Initialize();
            Database.Initialiser();
            Application.Run(new Form1());
        }
    }
}