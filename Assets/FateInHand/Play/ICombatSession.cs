using System.Collections.Generic;
using FateInHand.Core;
namespace FateInHand.Play {
 // Shared by the two presentation backends. The local adapter still owns the
 // referee. Do not serialize Duel, hidden inputs or the raw log to a network peer.
 public interface ICombatSession {
  int Seat {get;}
  event System.Action<PublicEvent> Occurred;
  SeatState d {get;}
  List<string> log {get;}
  bool Done {get;}
  bool Mine {get;}
  bool Ask {get;}
  bool Draw {get;}
  void Step(long now);
  bool Submit(int window,Hand hand,long now);
  bool Act(int window,Option option,long now);
  IEnumerable<Option> Options();

 }
}
