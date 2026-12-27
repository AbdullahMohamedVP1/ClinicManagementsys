using AutoMapper;
using ClinicManagement.DTOs.Doctors;
using ClinicManagement.Entities;
using ClinicManagement.Exceptions;
using ClinicManagement.Repositories.Interfaces;
using ClinicManagement.Services.Interfaces;

namespace ClinicManagement.Services.Classes
{
    public class DoctorService : IDoctorService
    {
        private readonly IDoctorRepository _doctorRepository;
        private readonly IGenericRepository<Clinic> _clinicRepository;
        private readonly IMapper _mapper;

        public DoctorService(IDoctorRepository doctorRepository,
            IGenericRepository<Clinic> clinicRepository,
            IMapper mapper)
        {
            _doctorRepository = doctorRepository;
            _clinicRepository = clinicRepository;
            _mapper = mapper;
        }
        public async Task<IEnumerable<DoctorDto>> GetAllAsync(CancellationToken ct = default)
        {
            var doctors = await _doctorRepository.GetAllWithClinicAsync(ct);
            return _mapper.Map<IEnumerable<DoctorDto>>(doctors);
        }
        public async Task<DoctorDto?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            var doctor = await _doctorRepository.GetByIdWithClinicAsync(id, ct);
            if (doctor is null) return null;
            return _mapper.Map<DoctorDto>(doctor);
        }
        public async Task<IEnumerable<DoctorDto>?> GetByClinicAsync(int clinicId, CancellationToken ct = default)
        {
            if (!await _clinicRepository.AnyAsync(c => c.Id == clinicId, ct))
                return null;

            return _mapper.Map<IEnumerable<DoctorDto>>(await _doctorRepository.GetByClinicAsync(clinicId, ct));

        }

        public async Task<DoctorDto> CreateAsync(CreateDoctorDto dto, CancellationToken ct = default)
        {
            await ValidateAsync(dto.Email, dto.Phone, dto.ClinicId, null, ct);

            var doctor = _mapper.Map<Doctor>(dto);
            await _doctorRepository.AddAsync(doctor, ct);

            return _mapper.Map<DoctorDto>(await _doctorRepository.GetByIdWithClinicAsync(doctor.Id, ct));
        }

        public async Task<bool> UpdateAsync(int id, UpdateDoctorDto dto, CancellationToken ct = default)
        {
            var doctor = await _doctorRepository.GetByIdAsync(id, ct);
            if (doctor is null) return false;

            await ValidateAsync(dto.Email, dto.Phone, dto.ClinicId, id, ct);

            _mapper.Map(dto, doctor);
            await _doctorRepository.UpdateAsync(doctor, ct);
            return true;
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
        {
            var doctor = await _doctorRepository.GetByIdAsync(id, ct);
            if (doctor is null) return false;

            await _doctorRepository.DeleteAsync(doctor, ct);
            return true;
        }

        //doctorId : null on create , id of the updated doctor on update (to exclude it from the duplicate checks)
        private async Task ValidateAsync(string email, string phone, int clinicId, int? doctorId, CancellationToken ct)
        {
            if (!await _clinicRepository.AnyAsync(c => c.Id == clinicId, ct))
                throw new Exception($"Clinic with id : {clinicId} does not exist"); //Will be replaced with BadRequestException

            if (await _doctorRepository.AnyAsync(d => d.Email == email && (doctorId == null || d.Id != doctorId), ct))
                throw new ConflictException($"A doctor with the email : {email} already exists");

            if (await _doctorRepository.AnyAsync(d => d.Phone == phone && (doctorId == null || d.Id != doctorId), ct))
                throw new ConflictException($"A doctor with the phone : {phone} already exists");
        }
    }
}
