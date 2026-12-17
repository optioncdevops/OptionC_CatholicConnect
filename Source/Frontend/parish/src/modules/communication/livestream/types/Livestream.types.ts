/** The featured broadcast (`LivestreamFeaturedResult`); `startsAt` and `endsAt` are UTC date-times, `status` is 1 upcoming, 2 live, 3 ended. */
export interface LivestreamFeatured {
  id: number
  title: string
  presider: string
  startsAt: string
  endsAt: string
  whenText: string
  streamUrl: string
  replayUrl: string
  status: number
}

/** One row of the Upcoming Broadcasts list (`LivestreamUpcomingResult`); `startsAt` is a UTC date-time. */
export interface LivestreamUpcoming {
  id: number
  title: string
  presider: string
  startsAt: string
  whenText: string
  tag: string
}

/** One recorded homily (`LivestreamHomilyResult`). */
export interface LivestreamHomily {
  id: number
  title: string
  subtitle: string
  durationSeconds: number
  videoUrl: string
}

/** One faith formation video (`LivestreamVideoResult`); `progress` is 0 none, 1 watched, 2 continue watching. */
export interface LivestreamVideo {
  id: number
  title: string
  category: string
  durationSeconds: number
  videoUrl: string
  progress: number
}

/** The answer of `GetLivestream`; `featured` is null when no broadcast exists. */
export interface LivestreamData {
  featured: LivestreamFeatured | null
  upcoming: LivestreamUpcoming[]
  homilies: LivestreamHomily[]
  videos: LivestreamVideo[]
}

/** The JSON body of `SaveVideoProgress`; `status` is 1 watched, 2 continue watching. */
export interface VideoProgressInput {
  id: number
  status: number
}

/** One hour of the adoration day (`AdorationHourResult`); `startHour` is 0 to 23. */
export interface AdorationHour {
  id: number
  startHour: number
  adorers: number
  isMine: boolean
}

/** The answer of `GetAdoration`; `dayDate` and `location` are null when no adoration is planned. */
export interface AdorationData {
  dayDate: string | null
  location: string | null
  hours: AdorationHour[]
}

/** The JSON body of `SignUpAdoration`. */
export interface AdorationSignUpInput {
  id: number
}

/** The member's go-live reminder (`LivestreamReminderResult`) and the JSON body of `SaveLivestreamReminder`. */
export interface LivestreamReminder {
  isOn: boolean
}
