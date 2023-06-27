using Microsoft.Extensions.Logging;
using TStuff.Data.Repositories;
using TStuff.Model.Data;

namespace TStuff.Logic.Services
{
	public class Service<M> : IService<M> where M : Document
	{
		protected readonly IRepository<M> repository;
		private readonly ILogger<Service<M>> logger;

		public Service(IRepository<M> repository, ILogger<Service<M>> logger)
		{
			this.repository = repository;
			this.logger = logger;
		}
	}
}
