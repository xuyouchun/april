// The native part of the test assembly of test_native_resource.py: it is a resource of the assembly, not a file on the path.

#ifdef _WIN32
#define EXPORT __declspec(dllexport)
#else
#define EXPORT __attribute__((visibility("default")))
#endif

EXPORT int part_abi_version(void) { return 7; }

EXPORT int part_add(int a, int b) { return a + b; }

EXPORT long long part_sum(const int * values, int count)
{
    long long sum = 0;
    for (int k = 0; k < count; k++)
        sum += values[k];
    return sum;
}

EXPORT void part_fill(int * out, int count)
{
    for (int k = 0; k < count; k++)
        out[k] = k * k;
}
