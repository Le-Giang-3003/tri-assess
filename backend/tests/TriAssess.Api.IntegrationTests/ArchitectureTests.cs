using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TriAssess.Application.Common.Abstractions;
using TriAssess.Domain.Evidence;
using TriAssess.Infrastructure.Persistence;

namespace TriAssess.Api.IntegrationTests;

/// <summary>
/// NFR-17 · Ranh giới bốn tầng của <c>backend/CLAUDE.md</c> §2: mũi tên phụ thuộc chỉ đi vào trong.
/// </summary>
/// <remarks>
/// Đọc tham chiếu của assembly ĐÃ BUILD: một <c>using</c> sai tầng mà được dùng thật thì lộ ngay ở đây.
/// </remarks>
public sealed class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(SubmissionArtifact).Assembly;
    private static readonly Assembly Application = typeof(IApplicationDbContext).Assembly;
    private static readonly Assembly Infrastructure = typeof(ApplicationDbContext).Assembly;
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static string[] ReferencesOf(Assembly assembly, params string[] forbiddenPrefixes) =>
        assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => forbiddenPrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal)))
            .ToArray();

    /// <summary>Bỏ <c>DevTools/</c>: công cụ chỉ chạy ở máy dev, đọc thẳng database là việc của nó.</summary>
    private static IEnumerable<Type> Controllers() =>
        Api.GetTypes().Where(t =>
            t.IsSubclassOf(typeof(ControllerBase))
            && !t.IsAbstract
            && t.Namespace != "TriAssess.Api.DevTools");

    private static IEnumerable<MethodInfo> Actions() =>
        Controllers().SelectMany(t =>
            t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly));

    [Fact]
    public void Domain_khong_tham_chieu_tang_nao_va_khong_dung_package_nao()
    {
        var outside = Domain.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => !name.StartsWith("System.", StringComparison.Ordinal) && name != "netstandard");

        Assert.Empty(outside);
    }

    [Fact]
    public void Application_khong_biet_Infrastructure_Api_HTTP_hay_nha_cung_cap_database() =>
        Assert.Empty(ReferencesOf(
            Application,
            "TriAssess.Infrastructure",
            "TriAssess.Api",
            "Microsoft.AspNetCore",
            "Microsoft.Data",
            "Microsoft.EntityFrameworkCore.SqlServer"));

    [Fact]
    public void Infrastructure_khong_tham_chieu_Api() =>
        Assert.Empty(ReferencesOf(Infrastructure, "TriAssess.Api"));

    [Fact]
    public void Controller_khong_truy_van_database_truc_tiep()
    {
        var offenders = Controllers()
            .Where(t => t.GetConstructors()
                .SelectMany(c => c.GetParameters())
                .Any(p => typeof(IApplicationDbContext).IsAssignableFrom(p.ParameterType)))
            .Select(t => t.Name);

        Assert.Empty(offenders);
    }

    [Fact]
    public void Controller_khong_nhan_va_khong_tra_entity()
    {
        // Entity là class có bảng, tức là kiểu của một DbSet — hằng số của Domain thì không tính.
        var entities = typeof(IApplicationDbContext).GetProperties()
            .Where(p => p.PropertyType.IsGenericType)
            .Select(p => p.PropertyType.GetGenericArguments()[0])
            .ToHashSet();

        Assert.NotEmpty(entities);

        static IEnumerable<Type> Flatten(Type type) =>
            type.GetGenericArguments().SelectMany(Flatten).Prepend(type);

        var offenders = Actions()
            .Where(m => m.GetParameters()
                .Select(p => p.ParameterType)
                .Append(m.ReturnType)
                .SelectMany(Flatten)
                .Any(entities.Contains))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}");

        Assert.Empty(offenders);
    }

    [Fact]
    public void NFR_07_moi_endpoint_nhan_file_cho_qua_duoc_file_50_MB()
    {
        static bool TakesFile(Type type) =>
            type == typeof(IFormFile)
            || (type.Assembly == Api && type.GetProperties().Any(p => p.PropertyType == typeof(IFormFile)));

        var uploads = Actions().Where(m => m.GetParameters().Any(p => TakesFile(p.ParameterType))).ToList();

        Assert.NotEmpty(uploads);
        Assert.All(uploads, m =>
        {
            // Trần của attribute là field riêng tư, nên đọc đúng con số đã khai ở metadata.
            var declared = m.GetCustomAttributesData()
                .Where(a => a.AttributeType == typeof(RequestSizeLimitAttribute))
                .Select(a => (long)a.ConstructorArguments[0].Value!)
                .SingleOrDefault();

            Assert.True(
                declared > ArtifactFileRules.MaxFileBytes,
                $"{m.DeclaringType!.Name}.{m.Name} thiếu [RequestSizeLimit(UploadLimits.MaxRequestBytes)].");
        });
    }
}
