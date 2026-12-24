using AutoElite.Client.Api.Models;

namespace AutoElite.Mobile.Pages;

/// <summary>A free practice slot for which the office or an instructor books a student, passed to the page that books.</summary>
/// <param name="Slot">The slot, whose vehicle the contract must fit.</param>
/// <param name="IsOwn">
/// Whether the slot is of the signed-in instructor, who books their own students and those without an instructor; the
/// office books any student.
/// </param>
public sealed record BookStudentRequest(DrivingSlotItem Slot, bool IsOwn);
