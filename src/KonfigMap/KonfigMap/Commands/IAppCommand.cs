using System.CommandLine;

namespace KonfigMap.Commands;

internal interface IAppCommand
{
    Command Command { get; }
}