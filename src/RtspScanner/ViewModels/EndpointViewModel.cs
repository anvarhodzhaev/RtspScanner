using CommunityToolkit.Mvvm.ComponentModel;
using RtspScanner.Models;

namespace RtspScanner.ViewModels;

public partial class EndpointViewModel : ObservableObject
{
    public RtspEndpoint Model { get; }

    public EndpointViewModel(RtspEndpoint model)
    {
        Model = model;
    }

    public string IpAddress => Model.IpAddress;
    public int Port => Model.Port;
    public string Path => Model.Path;
    public string FullUrl => Model.FullUrl;
    public string Status => Model.Status switch
    {
        EndpointStatus.PortOpen => "Порт открыт",
        EndpointStatus.RtspResponding => "RTSP отвечает",
        EndpointStatus.StreamValidated => "Поток найден",
        EndpointStatus.AuthRequired => "Нужна авторизация",
        EndpointStatus.Failed => "Ошибка",
        _ => "Неизвестно"
    };
    public string VideoCodec => Model.VideoCodec ?? "—";
    public string AudioCodec => Model.AudioCodec ?? "—";
    public string Resolution => Model.Resolution ?? "—";
    public DateTime DiscoveredAt => Model.DiscoveredAt;
    public bool RequiresAuth => Model.RequiresAuth;
    public EndpointStatus StatusEnum => Model.Status;
}
