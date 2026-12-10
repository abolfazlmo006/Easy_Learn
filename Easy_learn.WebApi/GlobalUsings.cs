global using Easy_Learn.Domain.Enums;

// These global usings used to live in files that moved to Easy_Learn.Application.
// They are kept here so WebApi keeps the same implicit imports it had before the move.
global using AutoMapper;
global using Easy_Learn.Application.Authorization.Policies;
global using Easy_Learn.Application.Common;
global using Easy_Learn.Application.Contracts;
global using Easy_Learn.Application.Contracts.Repositories;
global using Easy_Learn.Application.Contracts.Services;
global using Easy_Learn.Application.DTOs.CourseDto;
global using Easy_Learn.Application.DTOs.UserDto;
global using Easy_Learn.Application.Services;
global using Easy_Learn.Domain.Entities;
global using Easy_Learn.Infrastructure.Repositories;
global using Easy_Learn.Infrastructure.Services;
global using Easy_learn.WebApi.Services;
global using FluentValidation;
