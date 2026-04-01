namespace Ost.Core.Models;

/// <summary>
/// Full details of a message (used in read command).
/// </summary>
public class MessageDetail : MessageInfo
{
    public string BodyText { get; init; } = "";
    public string BodyHtml { get; init; } = "";
    public string BodyType { get; init; } = "";
    public List<AttachmentInfo> Attachments { get; init; } = [];
    public List<RecipientInfo> Recipients { get; init; } = [];
}
