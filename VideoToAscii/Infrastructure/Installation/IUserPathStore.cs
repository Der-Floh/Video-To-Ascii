namespace VideoToAscii.Infrastructure.Installation;

internal interface IUserPathStore
{
    string Read();

    void Write(string path);
}
