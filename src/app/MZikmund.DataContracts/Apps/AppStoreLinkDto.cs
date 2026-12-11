namespace MZikmund.DataContracts.Apps;

public enum AppStoreKind
{
	Microsoft,
	Apple,
	GooglePlay,
	Web,
}

public record AppStoreLinkDto(AppStoreKind Store, string Url);
