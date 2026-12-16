using System.Windows.Forms;

namespace FergoETS2Dash {
	//What a button of the client does: it presses an action of the game or, if that isn't possible, a key
	public class EventMapping {
		public string Nome;
		public string FriendlyKey = "";
		public Keys KeyCode;
		public string Action = GameAction.None;

		public void SetKey(Keys key) {
			KeyCode = key;
			FriendlyKey = key == Keys.None ? "" : key.ToString();
		}
	}
}
