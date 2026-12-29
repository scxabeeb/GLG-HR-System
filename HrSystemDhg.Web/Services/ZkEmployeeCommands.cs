using System.Text;
using System.Text.RegularExpressions;
using HrSystemDhg.Web.Models;

namespace HrSystemDhg.Web.Services;

public static class ZkEmployeeCommands
{
    public static string Label(ZkDeviceCommand command) => command.DeleteTemplate ? command.FingerSlot.HasValue ? $"Delete fingerprint slot {command.FingerSlot + 1}" : command.BiometricType == 1 ? "Delete employee fingerprints" : "Delete saved face" : command.BiometricType == 8 ? "Palm print enrollment" : command.BiometricType == 6 ? "Palm vein enrollment" : command.BiometricType == 9 ? "Visible-light face enrollment" : command.BiometricType == 2 ? "Face enrollment" : command.FingerSlot.HasValue ? "Fingerprint enrollment" : "Employee sync";

    public static string Status(ZkDeviceCommand command) => command.Result switch
    {
        0 when command.DeleteTemplate => "Terminal acknowledged deletion. Confirm the selected biometric is absent on the reader before enrolling again. Attendance history is preserved.",
        0 when command.FingerSlot.HasValue || command.BiometricType.HasValue =>
            "Request acknowledged · biometric enrollment NOT verified. Complete capture at the terminal and test a verification scan.",
        0 => "Employee profile command acknowledged · this does not enroll biometrics",
        int code => $"Terminal returned {code} · {(command.DeleteTemplate ? "deletion" : "enrollment")} not confirmed",
        _ when command.ExpiresUtc <= DateTime.UtcNow => command.SentUtc == null ? "Expired before sending" : $"No terminal acknowledgement · {(command.DeleteTemplate ? "deletion" : "enrollment")} not confirmed",
        _ => command.SentUtc == null ? $"Queued · {(command.DeleteTemplate ? "not deleted" : "not enrolled")}" : $"Sent · awaiting terminal response; {(command.DeleteTemplate ? "not deleted" : "not enrolled")}"
    };

    public static string Payload(ZkDeviceCommand command) => command.DeleteTemplate ? DeletePayload(command) : command.BiometricType switch
    {
        2 or 6 or 8 or 9 => $"ENROLL_BIO TYPE={command.BiometricType}\tPIN={command.Pin}\tCardNo=\tRETRY=3\tOVERWRITE=0",
        null when command.FingerSlot is int slot => $"ENROLL_FP PIN={command.Pin}\tFID={slot}\tRETRY=3\tOVERWRITE=0",
        null => $"DATA UPDATE USERINFO PIN={command.Pin}\tName={command.Name}\tPri=0",
        _ => throw new InvalidOperationException("Unsupported biometric enrollment type.")
    };

    private static string DeletePayload(ZkDeviceCommand command)
    {
        if (!ValidPin(command.Pin)) throw new InvalidOperationException("A valid employee PIN is required for biometric deletion.");
        if (command.FingerSlot is int slot && slot is >= 0 and <= 9 && command.BiometricType == null)
            return $"DATA DELETE FINGERTMP PIN={command.Pin}\tFID={slot}";
        if (command.FingerSlot == null && command.BiometricType == 2)
            return $"DATA DELETE FACE PIN={command.Pin}";
        if (command.FingerSlot == null && command.BiometricType == 1)
            return $"DATA DELETE FINGERTMP PIN={command.Pin}";
        throw new InvalidOperationException("Select one fingerprint slot or the employee's saved face.");
    }

    public static bool ValidPin(string? pin) => pin != null && Regex.IsMatch(pin, @"\A[1-9][0-9]{0,8}\z");

    public static ZkDeviceCommand Create(ZkDevice device, Employee employee, int? fingerSlot = null, int? biometricType = null)
    {
        if (biometricType is not (null or 2 or 6 or 8 or 9)) throw new ArgumentOutOfRangeException(nameof(biometricType));
        var name = new StringBuilder();
        var bytes = 0;
        if (fingerSlot == null)
        {
            foreach (var rune in employee.FullName.Trim().EnumerateRunes())
            {
                if (Rune.IsControl(rune)) continue;
                if (bytes + rune.Utf8SequenceLength > 24) break;
                name.Append(rune.ToString());
                bytes += rune.Utf8SequenceLength;
            }
        }

        return new()
        {
            DeviceId = device.Id, Serial = device.PushSerial!, Address = device.PushAddress!,
            Pin = employee.ZkPin!, Name = name.ToString(), FingerSlot = fingerSlot, BiometricType = biometricType,
            ExpiresUtc = fingerSlot.HasValue || biometricType.HasValue ? DateTime.UtcNow.AddMinutes(3) : DateTime.UtcNow.AddDays(1)
        };
    }
}
