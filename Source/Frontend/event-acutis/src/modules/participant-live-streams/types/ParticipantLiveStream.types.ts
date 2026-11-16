/** One live stream of the event of a Confirmed booking, link-only (`LiveStreamResult`); `startsAt` and `endsAt` are local to the time zone of the event (`2026-11-20T09:00:00`). */
export interface MyLiveStream {
  id: number
  title: string
  description: string | null
  joinUrl: string
  meetingId: string | null
  passcode: string | null
  startsAt: string
  endsAt: string
  createdAt: string
}

/** The live streams of the event of one Confirmed booking (`ParticipantBooking/GetMyLiveStreams`, `ParticipantLiveStreamResult`). */
export interface MyLiveStreamList {
  eventName: string
  /** The time zone of the event; every time of the page is local to it. */
  timeZoneId: string
  items: MyLiveStream[]
}

/** The router state of `/my-live-streams`: the booking whose event's live streams are shown. */
export interface MyLiveStreamsState {
  bookingId: number
}
