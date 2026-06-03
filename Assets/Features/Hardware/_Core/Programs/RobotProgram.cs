namespace TruOS.Features.Hardware.Executables
{
    public class RobotProgram
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public RobotProgram(string name, string description = null)
        {
            Name = name;
            Description = description ?? string.Empty;
        }
    }
}