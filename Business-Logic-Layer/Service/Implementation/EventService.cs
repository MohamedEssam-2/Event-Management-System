using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Business_Logic_Layer.DTO.AccountDTO;
using Business_Logic_Layer.DTO.CategoryDTO;
using Business_Logic_Layer.DTO.EventDTO;
using Business_Logic_Layer.DTO.PaginationDTO;
using Business_Logic_Layer.DTO.RegistrationDTO;
using Business_Logic_Layer.Exceptions;
using Business_Logic_Layer.Exceptions.CategoryExceptions;
using Business_Logic_Layer.Exceptions.UserExceptions;
using Business_Logic_Layer.Service.Interface;
using Data_Access_Layer.Enum;
using Data_Access_Layer.Models;
using Data_Access_Layer.Repository.Interface;
using Data_Access_Layer.Specifications.EventSpecifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Business_Logic_Layer.Service.Implementation
{
    public class EventService(IUnitOfWork _unitOfWork, IMapper _mapper , UserManager<ApplicationUser> _userManager , ICurrentUserService _currentUser , IUploadService _uplaodService , ICacheService _cacheService , ILogger<EventService> _logger) : IEventService
    {
        public async Task<ServiceResponse<int>> CreateEvent(CreateEventDTO eventDTO)
        {
            var userId = _currentUser.UserId;
            if (userId == null)
            {
                throw new UnauthorizedException("User is not authenticated.");
            }
            var user = await _userManager.FindByIdAsync(eventDTO.OrganizerId);
            if (user == null)
            {
                throw new UserNotFoundException(eventDTO.OrganizerId);
            }
            if(eventDTO.Date.Date < DateTime.UtcNow.Date)
            {
                throw new BadRequestException("Event date cannot be in the past.");
            }
            if (user.Id != _currentUser.UserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to create an event for this organizer.");
            }

            var Category =await _unitOfWork.GetRepository<Category,int>().GetById(eventDTO.CategoryId);
            if (Category == null)
            {
                throw new CategoryNotFoundException(eventDTO.CategoryId);
            }

            var entity = _mapper.Map<Event>(eventDTO);
            if (eventDTO.Image is not null)
            {
                var photo = await _uplaodService.UploadImageAsync(eventDTO.Image,"EventManagement/Events");
                entity.ImageUrl = photo.Url;
                entity.PublicId = photo.PublicId;
            }
            var CreateEntity = await _unitOfWork.GetRepository<Event, int>().Create(entity);
            CreateEntity.CreatedBy = _currentUser.FullName;
            CreateEntity.CreatedAt = DateTime.UtcNow;   
            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("Event {EventId} created successfully by user {UserId}", eventDTO.Name, _currentUser.UserId);
            await _cacheService.RemoveByPrefixAsync("/api/Event");
            return new ServiceResponse<int>
            {
                Data = CreateEntity.Id,
                Success = true,
                Message = "Event created successfully"
            };
        }

        public async Task<bool> DeleteEvent(int id)
        {
           var entity=await _unitOfWork.GetRepository<Event,int>().GetById(id);
            if (entity is null) 
            {
                throw new EventNotFoundException(id);
            }
            if (entity.IsDeleted)
                throw new EventDeletedException(id);

            if (entity.OrganizerId != _currentUser.UserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to manage this event.");
            }

            if (!string.IsNullOrWhiteSpace(entity.PublicId))
            {
                await _uplaodService.DeleteImageAsync(entity.PublicId);
            }
            entity.IsDeleted = true;
            _unitOfWork.GetRepository<Event, int>().Delete(entity);
            entity.DeletedBy = _currentUser.FullName;
            entity.DeletedDate = DateTime.UtcNow;
            var result = await _unitOfWork.SaveChangesAsync();
            if (result > 0)
            {
                await _cacheService.RemoveByPrefixAsync("/api/Event");
                _logger.LogInformation("Event {EventId} deleted successfully by user {UserId}", id, _currentUser.UserId);
            }
            return result > 0;
        }

        public async Task<ServiceResponse<PagedResultDTO<ReadAllEventDTO>>> GetAllEvents(string? Search, int PageIndex, int PageSize, string sortBy)
        {
            var spec = new EventWithCategorySpecification(Search!, PageIndex, PageSize, sortBy);
            var Events=await _unitOfWork.GetRepository<Event, int>().GetAll(spec);
            if (Events == null || !Events.Any())
            {
                return new ServiceResponse<PagedResultDTO<ReadAllEventDTO>>
                {
                    Success = false,
                    Message = "Cant Find Any Event ."
                };
            }
            var EventDTO=_mapper.Map<List<ReadAllEventDTO>>(Events);
            var totalCount = await _unitOfWork.GetRepository<Event, int>().CountAsync(spec);
            var result = new PagedResultDTO<ReadAllEventDTO>
            {
                TotalCount = totalCount,
                PageIndex = PageIndex,
                PageSize = PageSize,
                Data = EventDTO
            };
            return new ServiceResponse<PagedResultDTO<ReadAllEventDTO>>
            {
                Success = true,
                Data = result,
                Message = "Events Found Successfully"
            };
        }

        

        public async Task <ServiceResponse<ReadAllEventDTO>> GetEventById(int id)
        {
            var spec = new EventWithCategorySpecification(id);
         var Evetns = await _unitOfWork.GetRepository<Event, int>().GetById(spec);
            if (Evetns is null)
            {
                throw new EventNotFoundException(id);
            }
            var EventDTO =  _mapper.Map<ReadAllEventDTO>(Evetns);

            return new ServiceResponse<ReadAllEventDTO>
            {
                Success = true,
                Data = EventDTO,
                Message = "Event Found Successfully"
            };
        }



        public async Task<ReadAllEventDTO> UpdateEvent(int id, UpdateEventDTO eventDTO)
        {
            var spec = new EventWithCategorySpecification(id);
            var entity = await _unitOfWork.GetRepository<Event, int>().GetById(spec);
            if (entity is null)
            {
                throw new EventNotFoundException(id);
            }
            if (entity.IsDeleted)
            {
                throw new EventDeletedException(id);
            }
            if (entity.OrganizerId != _currentUser.UserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to manage this event.");
            }

            if (eventDTO.Name != null)
                entity.Name = eventDTO.Name;

            var dateChanged = eventDTO.Date.HasValue && eventDTO.Date.Value != entity.Date;

            if (eventDTO.Date.HasValue)
                entity.Date = eventDTO.Date.Value;

            if (eventDTO.Location != null)
                entity.Location = eventDTO.Location;

            if (eventDTO.MaxAttendees.HasValue)
                entity.MaxAttendees = eventDTO.MaxAttendees.Value;

            if (eventDTO.Price.HasValue)
                entity.Price = eventDTO.Price.Value;

            // Completed to Scheduled 
            // Scheduled to Canceld

            if (eventDTO.Status.HasValue)
            {
                if (entity.Status == EventStatus.Completed)
                {
                    throw new BadRequestException("Completed event cannot change its status.");
                }

                if (entity.Status == EventStatus.Canceled)
                {
                    throw new BadRequestException("Canceled event cannot change its status.");
                }
                entity.Status = eventDTO.Status.Value;
            }
            if (eventDTO.Description!=null)
                entity.Description = eventDTO.Description;

            var oldPublicId = entity.PublicId;

            if (eventDTO.Image is not null)
            {
                var photo = await _uplaodService.UploadImageAsync(eventDTO.Image, "EventManagement/Events");

                entity.ImageUrl = photo.Url;
                entity.PublicId = photo.PublicId;
            }
            //entity.UpdatedBy

            _unitOfWork.GetRepository<Event, int>().Update(entity);
            entity.UpdatedBy = _currentUser.FullName;
            entity.UpdatedAt = DateTime.UtcNow;

            if (dateChanged)
            {
                var registrations = await _unitOfWork.GetRepository<Registration, int>()
                    .GetAll(new EventRegistrationsSpecification(id));
                foreach (var registration in registrations)
                {
                    registration.ReminderSentAt = null;
                }
            }


            await _unitOfWork.SaveChangesAsync();
            _logger.LogInformation("Event {EventId} updated successfully by user {UserId}", id, _currentUser.UserId);
            await _cacheService.RemoveByPrefixAsync("/api/Event");

            if (eventDTO.Image is not null &&  !string.IsNullOrWhiteSpace(oldPublicId))
            {
                await _uplaodService.DeleteImageAsync(oldPublicId);
            }

            return _mapper.Map<ReadAllEventDTO>(entity);
        }

        public async Task<ServiceResponse<PagedResultDTO<ReadAllEventDTO>>> GetAllEventsInCategory(int categoryid , int PageIndex, int PageSize, string sortBy)
        {
            var spec = new EventsByCategorySpecification(categoryid, PageIndex,PageSize ,sortBy);
            var entity = await _unitOfWork.GetRepository<Event, int>().GetAll(spec);
            if (!entity.Any())
            {
                throw new NotFoundException("No Events Found");
            }
            var EventDTO = _mapper.Map<List<ReadAllEventDTO>>(entity);
            var totalCount = await _unitOfWork.GetRepository<Event, int>().CountAsync(spec);
            var result = new PagedResultDTO<ReadAllEventDTO>
            {
                TotalCount = totalCount,
                PageIndex = PageIndex,
                PageSize = PageSize,
                Data = EventDTO
            };
            return new ServiceResponse<PagedResultDTO<ReadAllEventDTO>>
            {
                Success = true,
                Data = result,
                Message = "Events Found Successfully"
            };
        }

        public async Task<ServiceResponse<List<ReadAllEventDTO>>> GetMyEvents()
        {
            var userId = _currentUser.UserId;
            if (userId == null)
            {
                throw new UserNotFoundException(userId!);
            }
            var spec = new MyEventsSpecification(userId);
            var events = await _unitOfWork.GetRepository<Event, int>().GetAll(spec);
            var EventDTO = _mapper.Map<List<ReadAllEventDTO>>(events);
            return new ServiceResponse<List<ReadAllEventDTO>>
            {
                Success = true,
                Data = EventDTO,
                Message = "Events Found Successfully"
            };

        }

        public async Task<ServiceResponse<ReadAllEventDTO>> CancelEvent(int eventId)
        {
            var spec = new EventWithCategorySpecification(eventId);
            var entity = await _unitOfWork.GetRepository<Event, int>().GetById(spec);
            if(entity is null)
            {
                throw new EventNotFoundException(eventId);
            }
            if(entity.Status == EventStatus.Canceled)
            {
                throw new BadRequestException("Event is already canceled.");
            }
            if (entity.Status == EventStatus.Completed)
            {
                throw new BadRequestException("Completed event cannot be canceled.");
            }
            if(entity.OrganizerId != _currentUser.UserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this event.");
            }
            entity.Status = EventStatus.Canceled;
            entity.UpdatedBy = _currentUser.FullName;
            entity.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.GetRepository<Event, int>().Update(entity);
            await _unitOfWork.SaveChangesAsync();
            await _cacheService.RemoveByPrefixAsync("/api/Event");
            return new ServiceResponse<ReadAllEventDTO>
            {
                Success = true,
                Data = _mapper.Map<ReadAllEventDTO>(entity),
                Message = "Event canceled successfully."
            };

        }

        public async Task<ServiceResponse<PagedResultDTO<ReadAllEventDTO>>> GetUpcomingEvents(int PageIndex, int PageSize)
        {
            var spec = new UpcomingEventsSpecification(PageIndex,PageSize);
            var events = await _unitOfWork.GetRepository<Event, int>().GetAll(spec);
            var eventDTOs = _mapper.Map<List<ReadAllEventDTO>>(events);
            var totalCount = await _unitOfWork.GetRepository<Event, int>().CountAsync(spec);
            var result = new PagedResultDTO<ReadAllEventDTO>
            {
                TotalCount = totalCount,
                PageIndex = PageIndex,
                PageSize = PageSize,
                Data = eventDTOs
            };

            return new ServiceResponse<PagedResultDTO<ReadAllEventDTO>>
            {
                Success = true,
                Message = "Upcoming events retrieved successfully.",
                Data = result
            };

        }
    }
}
