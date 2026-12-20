﻿using CodeCampus.API.DTOs;

namespace CodeCampus.API.Services
{
    public interface ISectionService
    {
        Task<DisplaySectionDto> CreateSectionAsync(CreateSectionDto createSectionDto, int actorUserId, bool isAdmin);
        Task<DisplaySectionDto?> UpdateSectionAsync(int sectionId, UpdateSectionDto updateSectionDto, int actorUserId, bool isAdmin);
        Task<bool> DeleteSectionAsync(int sectionId, int actorUserId, bool isAdmin);
        Task<DisplaySectionDto?> GetSectionByIdAsync(int sectionId, int actorUserId, string actorRole);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsBySemesterIdAsync(int semesterId, int actorUserId, string actorRole, bool onlyActive = false);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsByInstructorIdAsync(int instructorId, bool onlyActive = false, bool includeJoinCode = false);
        Task<DisplaySectionDto?> GetSectionByJoinCodeAsync(string joinCode, int actorUserId, string actorRole);
        Task<IEnumerable<DisplaySectionDto>> GetSectionsByCourseIdAsync(int courseId, int actorUserId, string actorRole, bool onlyActive = false);
        Task<bool> ActivateSectionAsync(int sectionId, int actorUserId, bool isAdmin);
        Task<bool> DeactivateSectionAsync(int sectionId, int actorUserId, bool isAdmin);
    }
}