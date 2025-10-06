using System.Diagnostics;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Observability;

public static class TraceContext
{
    public static readonly ActivitySource Source = new("HappyHeadlines.Messaging");
    private static readonly TextMapPropagator Propagator = Propagators.DefaultTextMapPropagator;

    public static void Inject(IDictionary<string, object> headers, Activity? activity = null)
    {
        var act = activity ?? Activity.Current;
        if (act == null) return;

        Propagator.Inject(new PropagationContext(act.Context, Baggage.Current),
            headers,
            (carrier, key, value) => carrier[key] = value);
    }

    public static Activity? StartConsumerActivity(string name, IDictionary<string, object>? headers)
    {
        IEnumerable<string> Getter(IDictionary<string, object> c, string key)
            => c.TryGetValue(key, out var v) ? new[] { v?.ToString() ?? "" } : Array.Empty<string>();

        var ctx = Propagator.Extract(default, headers ?? new Dictionary<string, object>(), Getter);
        Baggage.Current = ctx.Baggage;

        return Source.StartActivity(name, ActivityKind.Consumer, ctx.ActivityContext);
    }
}