using MediatR;
using Template.Modules.Sample.Commands;
using Template.Modules.Sample.Models;

namespace Template.Modules.Sample.Handlers;

public class CreateSampleHandler : IRequestHandler<CreateSampleCommand, SampleEntity>
{
    public Task<SampleEntity> Handle(CreateSampleCommand request, CancellationToken cancellationToken)
    {
        var entity = new SampleEntity { Id = 1, Name = request.Name };
        return Task.FromResult(entity);
    }
}
