using Microsoft.OpenApi.Models;
using Npgsql;
using WebApplication.Models;
using WebApplication.Services;

namespace WebApplication.Endpoints;

public static class RollEndpoints
{
    public static void MapRollEndpoints(this Microsoft.AspNetCore.Builder.WebApplication app)
    {
        var group = app.MapGroup("/api/rolls").WithTags("Rolls");

        group.MapPost("/", async (RollRequest request, IRollService rollService) =>
            {
                if (request.Length <= 0 || request.Weight <= 0)
                {
                    return Results.BadRequest("Длина и вес должны быть положительными");
                }

                try
                {
                    var roll = await rollService.CreateRollAsync(request.Length, request.Weight);
                    return Results.Created($"/api/rolls/{roll.Id}", roll);
                }
                catch (NpgsqlException ex)
                {
                    return Results.Problem($"Ошибка базы данных: {ex.Message}", statusCode: 500);
                }
                catch (Exception ex)
                {
                    return Results.Problem($"Внутренняя ошибка: {ex.Message}", statusCode: 500);
                }
            })
            .WithName("CreateRoll")
            .WithOpenApi(operation => new OpenApiOperation(operation)
            {
                Summary = "Добавить рулон",
                Description = "Добавляет новый рулон металла на склад"
            });

        group.MapDelete("/{id:int}", async (int id, IRollService rollService) =>
            {
                if (id <= 0)
                {
                    return Results.BadRequest("ID должен быть положительным числом");
                }

                try
                {
                    var deletedRoll = await rollService.DeleteRollAsync(id);
                    
                    if (deletedRoll == null)
                    {
                        return Results.NotFound($"Рулон с ID {id} не найден");
                    }

                    return Results.Ok(deletedRoll);
                }
                catch (NpgsqlException ex)
                {
                    return Results.Problem($"Ошибка базы данных: {ex.Message}", statusCode: 500);
                }
                catch (Exception ex)
                {
                    return Results.Problem($"Внутренняя ошибка: {ex.Message}", statusCode: 500);
                }
            })
            .WithName("DeleteRoll")
            .WithOpenApi(operation => new OpenApiOperation(operation)
            {
                Summary = "Удалить рулон",
                Description = "Удаляет рулон с указанным ID со склада"
            });
        
        group.MapGet("/", async ([AsParameters] RollFilter filter, IRollService rollService) =>
            {
                try
                {
                    var rolls = await rollService.GetRollsAsync(filter);
                    return Results.Ok(rolls);
                }
                catch (NpgsqlException ex)
                {
                    return Results.Problem($"Ошибка базы данных: {ex.Message}", statusCode: 500);
                }
                catch (Exception ex)
                {
                    return Results.Problem($"Внутренняя ошибка: {ex.Message}", statusCode: 500);
                }
            })
            .WithName("GetRolls")
            .WithOpenApi(operation => new OpenApiOperation(operation)
            {
                Summary = "Получить список рулонов",
                Description = "Возвращает список рулонов на складе с фильтрацией"
            });
        
        group.MapGet("/statistics", async (DateTime startDate, DateTime endDate, IRollService rollService) =>
            {
                if (startDate > endDate)
                {
                    return Results.BadRequest("Дата начала должна быть раньше даты окончания");
                }

                try
                {
                    var statistics = await rollService.GetStatisticsAsync(startDate, endDate);
                    return Results.Ok(statistics);
                }
                catch (NpgsqlException ex)
                {
                    return Results.Problem($"Ошибка базы данных: {ex.Message}", statusCode: 500);
                }
                catch (Exception ex)
                {
                    return Results.Problem($"Внутренняя ошибка: {ex.Message}", statusCode: 500);
                }
            })
            .WithName("GetStatistics")
            .WithOpenApi(operation => new OpenApiOperation(operation)
            {
                Summary = "Статистика за период",
                Description = "Возвращает статистику по рулонам за указанный период"
            });
    }
}