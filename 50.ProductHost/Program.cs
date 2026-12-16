// Copyright (C) 2026 Luba Karpenko, Genie Soft LTD
// Licensed under GNU Affero General Public License v3.0.
// SPDX-License-Identifier: AGPL-3.0-only
// See LICENSE file. Original project: <https://github.com/lubochka/xiigen-open-llm>

namespace ProductHost;

using System.Collections;
using System.Net;
using AgentInfrastructure.Logical;
using ContinuousLearning;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProductHost.CapabilityServing;
using ProductHost.LearnedDomainServing;

public static class Program
{
    public const string ProductHostBoundary =
        "xiigen_product_host_loopback_capability_serving_no_public_deployment_no_training_no_product_ready";

    public static int Main(string[] args)
    {
        try
        {
            // The decision about the profile is moved into a separate method that does NOT run the application:
            // this way the choice is tested without starting the process. Main itself only calls and runs.
            var app = CreateHostFromProcessEnvironment(args);
            app.Run();
            return 0;
        }
        catch (ArgumentException)
        {
            Console.Error.WriteLine("PRODUCT_HOST_STARTUP_CONFIGURATION_INVALID");
            return 2;
        }
        catch (Exception exception) when (IsNonFatal(exception))
        {
            Console.Error.WriteLine("PRODUCT_HOST_NOT_READY");
            return 3;
        }
    }

    // The choice of the server profile AT THE ENTRY of startup: it is made BEFORE the replay verification
    // environment is prepared and before the generated capability profile is resolved. Here the application is only
    // created and not run, so the choice is tested without starting the process.
    //
    // Why the first case is needed. The learned branch does not use the replay verification capability
    // at all. While the preparation of this capability came first, a present but unusable configuration
    // of the replay verification stopped a startup that does not need someone else's state.
    public static WebApplication CreateHostFromProcessEnvironment(string[]? args)
    {
        // An empty argument list is a legitimate input: then both profiles are read from the environment.
        var normalizedArgs = args ?? [];

        // Case 1: the learned profile is configured, and the generated one is not. Preparing the environment
        // of the replay verification is not needed whatever its outcome, and its outcome does not decide the startup.
        if (LearnedDomainServingHostConfiguration.IsConfigured(
                normalizedArgs,
                Environment.GetEnvironmentVariable) &&
            !CapabilityServingProfileIsConfigured(normalizedArgs))
        {
            return CreateHost(normalizedArgs);
        }

        // Cases 2 and 3: the former startup logic verbatim, including the refusal on an unusable configuration
        // of the replay verification. The behaviour without a learned profile stays byte for byte as before.
        var replayVerification =
            ServerOwnedLogicalCapabilityReplayVerificationComposition
                .CreateFromProcessEnvironment();
        return replayVerification.IsSuccess &&
               replayVerification.Value is not null
            ? CreateHost(normalizedArgs, replayVerification.Value)
            : string.Equals(
                replayVerification.ErrorCode,
                ServerOwnedLogicalCapabilityReplayVerificationComposition
                    .ConfigurationRequiredErrorCode,
                StringComparison.Ordinal)
                ? CreateHost(normalizedArgs)
                : throw new ArgumentException(
                    replayVerification.ErrorCode ??
                    ServerOwnedLogicalCapabilityReplayVerificationComposition
                        .ConfigurationInvalidErrorCode);
    }

    public static WebApplication CreateHost(string[]? args = null)
        => CreateHostCore(args, replayVerificationCapability: null);

    public static WebApplication CreateHost(
        string[]? args,
        LogicalCapabilityReplayVerificationCapability
            replayVerificationCapability)
    {
        ArgumentNullException.ThrowIfNull(replayVerificationCapability);
        return CreateHostCore(args, replayVerificationCapability);
    }

    public static WebApplication CreateHost(
        string[]? args,
        ServerOwnedLegalTrainingTeacherAdmissionAuthority
            legalTeacherAdmissionAuthority)
    {
        ArgumentNullException.ThrowIfNull(legalTeacherAdmissionAuthority);
        var replayVerificationCapability = legalTeacherAdmissionAuthority
            .IssueReplayVerificationCapability();
        if (!replayVerificationCapability.IsSuccess ||
            replayVerificationCapability.Value is null)
        {
            throw new InvalidOperationException(
                replayVerificationCapability.ErrorCode ??
                LogicalCapabilityReplayVerificationCapability.RequiredErrorCode);
        }
        return CreateHostCore(args, replayVerificationCapability.Value);
    }

    private static WebApplication CreateHostCore(
        string[]? args,
        LogicalCapabilityReplayVerificationCapability?
            replayVerificationCapability)
    {
        var normalizedArgs = args ?? [];
        RejectExternalEndpointConfiguration(normalizedArgs, Environment.GetEnvironmentVariables());

        // The flag that the learned profile is configured is taken from the ONLY owner, the same one
        // that the profile choice at the entry of startup uses. There is no second rule of its own here.
        var learnedDomainProfileConfigured = LearnedDomainServingHostConfiguration.IsConfigured(
            normalizedArgs,
            Environment.GetEnvironmentVariable);

        // The profile of the ADDITIONAL learned endpoint is resolved FIRST: it may turn out to be
        // the only configured profile of this startup. An incomplete or unusable profile
        // refuses with a named reason here and not in the flag above.
        var learnedDomainConfiguration = learnedDomainProfileConfigured
            ? LearnedDomainServingHostConfiguration.Resolve(
                normalizedArgs,
                Environment.GetEnvironmentVariable)
            : null;

        // The generated capability profile stays MANDATORY in two cases: when there is no learned
        // profile at all (then the server behaviour is today's, byte for byte) and when it is nevertheless
        // configured itself and must be usable. If only the learned profile is configured, the generated
        // composition is not assembled and its routes are not mapped.
        var configuration = !learnedDomainProfileConfigured ||
                            CapabilityServingProfileIsConfigured(normalizedArgs)
            ? CapabilityServingHostConfiguration.ResolveRequired(
                normalizedArgs,
                Environment.GetEnvironmentVariable)
            : null;

        // Restore and validate the persisted serving graph before Kestrel can bind a listener.
        var composition = configuration is null
            ? null
            : replayVerificationCapability is null
                ? CapabilityServingCompositionRoot.Create(configuration)
                : CapabilityServingCompositionRoot.Create(
                    configuration,
                    replayVerificationCapability);
        if (composition is not null && (!composition.IsSuccess || composition.Value is null))
            throw new InvalidOperationException(composition.ErrorCode ?? "CAPABILITY_SERVING_NOT_READY");

        // The composition of the learned endpoint is assembled from already ACCEPTED state on disk: loading the memory
        // of topic choice and two recipients plus rebuilding the Wiki recipient. The wait here
        // happens once and before the listener is bound, as in the profile above.
        var learnedDomainComposition = learnedDomainConfiguration is null
            ? null
            : LearnedDomainServingCompositionRoot.CreateAsync(
                    learnedDomainConfiguration,
                    LearnedDomainServingCompositionRoot.CreateSessionStateAbsentStorage())
                .GetAwaiter()
                .GetResult();

        // An unusable composition of the learned endpoint stops the startup with its own reason.
        if (learnedDomainComposition is not null &&
            (!learnedDomainComposition.IsSuccess || learnedDomainComposition.Value is null))
        {
            throw new InvalidOperationException(
                learnedDomainComposition.ErrorCode ??
                LearnedDomainServingCompositionRoot.CompositionFailedErrorCode);
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = normalizedArgs,
            ApplicationName = typeof(Program).Assembly.FullName
        });
        RejectConfiguredEndpointSources(builder.Configuration);
        builder.Configuration.Sources.Clear();
        builder.WebHost.UseKestrel(options =>
        {
            options.Limits.MaxRequestBodySize =
                CapabilityServingAspNetEndpointMapper.MaximumRequestBodyBytes + 1;
            options.Listen(IPAddress.Loopback, 0);
        });
        builder.Logging.ClearProviders();

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers["X-XIIGen-Product-Ready"] = "false";
                context.Response.Headers["X-XIIGen-Performs-Training"] = "false";
                context.Response.Headers["X-XIIGen-DPO-Ready"] = "false";
                context.Response.Headers["X-XIIGen-Teacher-Ready"] = "false";
                context.Response.Headers["X-XIIGen-Host-Boundary"] = ProductHostBoundary;
                return Task.CompletedTask;
            });
            await next(context);
        });

        // The routes of the generated capability are mapped only when the composition is assembled: its
        // contract and its checks are not touched by this change.
        if (composition is not null)
            app.ConfigureCapabilityServing(composition.Value!);

        // The routes of the learned endpoint are mapped only when the connection composition is assembled.
        if (learnedDomainComposition is not null)
            app.ConfigureLearnedDomainServing(learnedDomainComposition.Value!);

        return app;
    }

    // Whether the generated capability profile is configured by at least one of its two sources. This is needed
    // so that an unusable generated profile still stops the startup, while its complete
    // absence, when the learned profile is configured, does not stop it.
    private static bool CapabilityServingProfileIsConfigured(IReadOnlyList<string> args)
    {
        // The argument name and the prefix of its second form are taken from the configuration itself and not written in here.
        var assignmentPrefix = CapabilityServingHostConfiguration.StateRootArgumentName + "=";

        // Either of the two argument forms means that the profile is configured by the caller.
        foreach (var argument in args)
        {
            // The first form: the argument name as a separate word.
            if (string.Equals(
                    argument,
                    CapabilityServingHostConfiguration.StateRootArgumentName,
                    StringComparison.Ordinal))
            {
                return true;
            }

            // The second form: the name and the value as one word with an equals sign.
            if (argument.StartsWith(assignmentPrefix, StringComparison.Ordinal))
                return true;
        }

        // There is no argument: what remains is the environment variable of the same profile.
        return !string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable(
                CapabilityServingHostConfiguration.StateRootEnvironmentName));
    }

    private static void RejectExternalEndpointConfiguration(
        IReadOnlyList<string> args,
        IDictionary environment)
    {
        var forbiddenArguments = new[]
        {
            "--urls",
            "--http_ports",
            "--https_ports",
            "--kestrel:",
            "--kestrel__"
        };
        foreach (var argument in args)
        {
            if (forbiddenArguments.Any(forbidden =>
                    argument.Equals(forbidden, StringComparison.OrdinalIgnoreCase) ||
                    argument.StartsWith(forbidden + "=", StringComparison.OrdinalIgnoreCase) ||
                    argument.StartsWith(forbidden, StringComparison.OrdinalIgnoreCase) &&
                    forbidden.EndsWith(':')))
            {
                throw new ArgumentException("External endpoint configuration is not allowed.");
            }
        }

        foreach (DictionaryEntry entry in environment)
        {
            var name = entry.Key?.ToString();
            var value = entry.Value?.ToString();
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(value))
                continue;

            if (name.Equals("ASPNETCORE_URLS", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("DOTNET_URLS", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("ASPNETCORE_HTTP_PORTS", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("ASPNETCORE_HTTPS_PORTS", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("DOTNET_HTTP_PORTS", StringComparison.OrdinalIgnoreCase) ||
                name.Equals("DOTNET_HTTPS_PORTS", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("KESTREL__ENDPOINTS__", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("External endpoint configuration is not allowed.");
            }
        }
    }

    private static void RejectConfiguredEndpointSources(IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration["urls"]) ||
            !string.IsNullOrWhiteSpace(configuration["http_ports"]) ||
            !string.IsNullOrWhiteSpace(configuration["https_ports"]) ||
            configuration.GetSection("Kestrel:Endpoints").GetChildren().Any())
        {
            throw new ArgumentException("External endpoint configuration is not allowed.");
        }
    }

    private static bool IsNonFatal(Exception exception)
        => exception is not OutOfMemoryException
           && exception is not StackOverflowException
           && exception is not AccessViolationException
           && exception is not AppDomainUnloadedException
           && exception is not BadImageFormatException
           && !string.Equals(
               exception.GetType().FullName,
               "System.Threading.ThreadAbortException",
               StringComparison.Ordinal);
}
