using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Data_Access_Layer.Models;
using Data_Access_Layer.Specifications.Base;

namespace Data_Access_Layer.Specifications.EventSpecifications
{
    public class EventsByCategorySpecification : BaseSpecification<Event, int>
    {
        public EventsByCategorySpecification(int categoryid, int PageIndex, int PageSize, string sortBy) : base(e => e.CategoryId == categoryid)
        {
            AddInclude(e => e.Category);
            switch (sortBy)
            {
                case "nameAsc":
                    AddOrderBy(e => e.Name);
                    break;
                case "nameDesc":
                    AddOrderByDescending(e => e.Name);
                    break;
                case "dateAsc":
                    AddOrderBy(e => e.Date);
                    break;
                case "dateDesc":
                    AddOrderByDescending(e => e.Date);
                    break;
                case "priceAsc":
                    AddOrderBy(e => e.Price);
                    break;
                case "priceDesc":
                    AddOrderByDescending(e => e.Price);
                    break;
                default:
                    AddOrderBy(e => e.Id);
                    break;
            }

            ApplyPagination(PageSize, PageIndex);
        }
    }
}
