// HireFlow.DataGen: command-line entry point. Commands are implemented in the issues listed in ISSUES_TRACKER.md.
var command = args.Length > 0 ? args[0] : "help";
Console.WriteLine($"HireFlow.DataGen: '{command}' is not implemented yet. See ISSUES_TRACKER.md.");
return 0;