using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Application.Common.Interfaces
{
    public interface ICommandBase;
    public interface ICommand : IRequest, ICommandBase;
    public interface ICommand<out TResponse> : IRequest<TResponse>, ICommandBase;
}
