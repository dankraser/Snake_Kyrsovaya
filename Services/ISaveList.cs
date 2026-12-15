namespace Snake.Services
{
    // Контракт сохранения/загрузки данных (как в предыдущих лабораторных):
    // код, который хранит рекорды, не знает, JSON это или XML.
    public interface ISaveList<T>
    {
        T Load(string path);
        void Save(T data, string path);
    }
}
