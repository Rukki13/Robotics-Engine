
public struct DobotErrorMesssage
{
    public int errorCode;
    public string errorDescription;
    public string errorDetails;

    public DobotErrorMesssage(string message)
    {
        bool succ = int.TryParse(message, out errorCode);
        if (succ)
        {
            (errorDescription, errorDetails) = GetErrorStrings(errorCode);
        }
        else
        {
            errorDescription = string.Empty;
            errorDetails = string.Empty;
        }
    }

    private static (string, string) GetErrorStrings(int code)
    {
        switch (code)
        {
            case 0:
                return ("No error", "The command has been delivered successfully.");
            case -1:
                return ("Command execution failed", "The command has been received but failed to be executed.");
            case -2:
                return ("Robot in alarm status", "The robot cannot execute commands in the alarm status. You need to clear the alarm and redeliver the command.");
            case -3:
                return ("Robot in emergency stop status", "The robot cannot execute commands in the emergency stop status. You need to release the emergency stop switch, clear the alarm and redeliver the command.");
            case -4:
                return ("Robot in power-off status", "The robot cannot execute commands in the power-off status. You need to power the robot on.");
            case -5:
                return ("Robot in script running status", "The robot cannot execute some commands when it is in the script running status, you need to pause/stop the script first.");
            case -6:
                return ("The axis and motion type of MoveJog command do not match", "Adjust the coord-type parameter. See the MoveJog command description for details.");
            case -7:
                return ("Robot in script paused status", "The robot cannot execute some commands when it is in the script paused status, you need to stop the script first.");
            case -8:
                return ("Robot certification expired", "The robot is in an unavailable status. Please contact FAE for assistance.");
            case -10000:
                return ("Command error", " The command does not exist");
            case -20000:
                return ("Parameter number error", " The number of parameters in the command is incorrect");
        }

        int wrongParam;
        if (code < -30000 && code > -40000)
        {
            wrongParam = (code + 30000) * -1;
            if (wrongParam == 1)
            {
                return ("When there is a parameter with name among the required parameters, it indicates that the type of any required parameter with name is incorrect. Otherwise, it indicates that the type of the first parameter is incorrect.", " -3000X indicates that the type of the required parameter is incorrect. When there is a required parameter with name, it indicates that the type of the required parameter with name is incorrect, such as joint=\"a\". Otherwise, the last number 1 indicates that the type of the first required parameter is incorrect.");
            }
            else
            {
                return ($"The type of required parameter without name {wrongParam} is incorrect", $"-3000X indicates that the parameter type is incorrect. The last number indicates that the type of required parameter {wrongParam} is incorrect.");
            }
        }
        else if (code < -40000 && code > -50000)
        {
            wrongParam = (code + 40000) * -1;
            if (wrongParam == 1)
            {
                return ("When there is a parameter with name among the required parameters, it indicates that the range of any required parameter with name is incorrect. The range of the first parameter is incorrect", " -4000X indicates that the range of the required parameter is incorrect. When there is a required parameter with name, it indicates that the range of the required parameter with name is incorrect, such as joint={999,999,999,999,999,999,999}. Otherwise, the last number 1 indicates that the range of the first required parameter is incorrect.");
            }
            else
            {
                return ($"The range of required parameter without name {wrongParam} is incorrect", $"-4000X indicates that the range of the required parameter is incorrect. The last number indicates that the range of required parameter {wrongParam} is incorrect.");
            }
        }
        else if (code < -50000 && code > -60000)
        {
            wrongParam = (code + 50000) * -1;
            if (wrongParam == 1)
            {
                return ("When there is a parameter with name among the optional parameters, it indicates that the type of any optional parameter with name is incorrect. Otherwise, it indicates that the type of the first optional parameter is incorrect.", "-5000X indicates that the type of the optional parameter is incorrect. When there is an optional parameter with name, it indicates that the type of the optional parameter with name is incorrect, such as user=\"ss\". Otherwise, the last bit 1 indicates that the type of the first optional parameter is incorrect.");
            }
            else
            {
                return ($"The type of optional parameter without name {wrongParam} is incorrect", $"-5000X indicates that the type of the optional parameter is incorrect. The last number indicates that the type of optional parameter {wrongParam} is incorrect.");
            }
        }
        else if (code < -60000 && code > -70000)
        {
            wrongParam = (code + 60000) * -1;
            if (wrongParam == 1)
            {
                return ("When there is a parameter with name among the optional parameters, it indicates that the range of any optional parameter with name is incorrect. Otherwise, it indicates that the range of the first optional parameter without name is incorrect.", "-6000X indicates that the range of the optional parameter is incorrect. When there is an optional parameter with name, it indicates that the optional parameter with name is incorrect, such as a=200. The last bit 1 indicates that the range of the first optional parameter is incorrect.");
            }
            else
            {
                return ($"The range of optional parameter without name {wrongParam} is incorrect", $"-60000 indicates that the range of the optional parameter is incorrect. The last number indicates that the range of optional parameter {wrongParam} is incorrect.");
            }
        }

        return ($"Unknown Error Code: {code}", $"");
    }
}

