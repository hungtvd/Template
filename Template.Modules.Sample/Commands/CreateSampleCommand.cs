using MediatR;
using Template.Modules.Sample.Models;

namespace Template.Modules.Sample.Commands;

public record CreateSampleCommand(string Name) : IRequest<SampleEntity>;
