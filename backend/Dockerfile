# syntax=docker/dockerfile:1.7
# EduCheck API: ko'p bosqichli yig'ish. Natijaviy obraz faqat ASP.NET runtime va nashr qilingan fayllardan iborat,
# root bo'lmagan "app" foydalanuvchisi bilan ishlaydi.
#
#   docker build -t educheck-api ./backend
#
# Korporativ proxy/CA ortida: --secret id=ca,src=/path/ca.crt (ixtiyoriy, obrazga kirmaydi).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Avval faqat loyiha fayllari: kod o'zgarsa ham paketlar keshdan olinadi.
COPY EduCheck.sln ./
COPY EduCheck.Domain/EduCheck.Domain.csproj EduCheck.Domain/
COPY EduCheck.Application/EduCheck.Application.csproj EduCheck.Application/
COPY EduCheck.Infrastructure/EduCheck.Infrastructure.csproj EduCheck.Infrastructure/
COPY EduCheck.API/EduCheck.API.csproj EduCheck.API/
RUN --mount=type=secret,id=ca,required=false \
    --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    if [ -f /run/secrets/ca ]; then cp /run/secrets/ca /usr/local/share/ca-certificates/extra-ca.crt && update-ca-certificates; fi \
    && dotnet restore EduCheck.API/EduCheck.API.csproj

COPY EduCheck.Domain/ EduCheck.Domain/
COPY EduCheck.Application/ EduCheck.Application/
COPY EduCheck.Infrastructure/ EduCheck.Infrastructure/
COPY EduCheck.API/ EduCheck.API/
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish EduCheck.API/EduCheck.API.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=0
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
# Tashqi vositalarsiz holat tekshiruvi: ilovaning o'zi /api/v1/health/ready ni so'raydi.
HEALTHCHECK --interval=30s --timeout=5s --start-period=40s --retries=3 \
    CMD ["dotnet", "EduCheck.API.dll", "--healthcheck"]
ENTRYPOINT ["dotnet", "EduCheck.API.dll"]
