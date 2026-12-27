using ClinicManagement.Contexts;
using ClinicManagement.Exceptions;
using ClinicManagement.Profiles;
using ClinicManagement.Repositories.Classes;
using ClinicManagement.Repositories.Interfaces;
using ClinicManagement.Services.Classes;
using ClinicManagement.Services.Interfaces;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ClinicManagement
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            /*
             1] Object creation from controller [Controller activation]
             2] Model binding
             3] Model validation 
             4] Formatting http response
             */
            builder.Services.AddControllers();

            //builder.Services.AddOpenApi();


            builder.Services.AddEndpointsApiExplorer();

            /*
             register swagger generator
             generatr OpenApi Json doc describing the APIs
             */
            builder.Services.AddSwaggerGen();

            builder.Services.AddDbContext<ClinicDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
            });
            builder.Services.AddAutoMapper(config =>
            {
                config.AddProfile(new MappingProfile());
            });

            #region Repositories
            builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
            #endregion
          
            #region Services

            builder.Services.AddScoped<IClinicService, ClinicService>();
            builder.Services.AddScoped<IDoctorService, DoctorService>();
            #endregion

            builder.Services.AddExceptionHandler<GlobalExceptionHandler>().AddProblemDetails();
            //builder.Services.AddProblemDetails();


            //register fluentvaldiation validators from the same assembly/project for that type
            builder.Services.AddValidatorsFromAssemblyContaining<Program>();

            //builder.Services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());




            var app = builder.Build();

            await app.MigrateAndSeedAsync();

            //Middlware : Pass exception to any implementation of IExceptionHandler
            app.UseExceptionHandler();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                //create an endpoint that expose the api doc as json
                // http://localhost:5048/openapi/v1.json

                //app.MapOpenApi();
                //app.MapOpenApi("openapi/v2.json");

                //Middlware making the generated doc accessible over http
                //http://localhost:5048/swagger/v1/swagger.json
                app.UseSwagger();

                //Middleware explore and testt the apis from the GUI
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();

            //Map controller actions as endpoints
            //allow incoming request to reach the correct controller endpoint
            //based on route attribute [Route] , [Httpget], [Httppost]
            app.MapControllers();

            app.Run();
        }
    }
}
