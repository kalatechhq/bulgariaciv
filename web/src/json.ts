// Small shared type guard for validating untrusted JSON at the fetch boundary.
export function isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
}
