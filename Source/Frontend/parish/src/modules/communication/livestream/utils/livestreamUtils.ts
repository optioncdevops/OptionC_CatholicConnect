import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import type { AdorationData, AdorationHour, LivestreamFeatured, LivestreamHomily, LivestreamUpcoming, LivestreamVideo } from '../types/Livestream.types'

/** The status codes of a broadcast (`LivestreamStatus`). */
export const LIVESTREAM_STATUS = Object.freeze({ upcoming: 1, live: 2, ended: 3 } as const)

/** The progress codes of a video and the status codes `SaveVideoProgress` takes (`VideoProgress`). */
export const VIDEO_PROGRESS = Object.freeze({ none: 0, watched: 1, continueWatching: 2 } as const)

/** An hour with fewer adorers than this is flagged as needing more. */
export const ADORATION_MIN_ADORERS = 2

/** The categories of the faith formation videos: the filter pills always show them (the admin chooses one when adding a video). */
export const VIDEO_CATEGORIES: readonly string[] = Object.freeze(['Sacraments', 'The Mass', 'For Kids', 'Adult Faith', 'Prayer', 'Scripture', 'Church History'])

/** The filter value that shows every category. */
export const VIDEO_CATEGORY_ALL = 'All'

/** Fixed texts of the Livestream & Videos tab. */
export const LIVESTREAM_TEXT = Object.freeze({
  noFeatured: 'No broadcast is scheduled.',
  reminderUpcoming: "You'll get a notification when we go live.",
  reminderWhileLive: 'We are live now. This reminder is for the next broadcast.',
  liveNoLink: 'We are live now. Join us in the church.',
  noUpcoming: 'No upcoming broadcasts.',
  noHomilies: 'No recorded homilies yet.',
  noVideos: 'No videos have been added yet.',
  noAdoration: 'No adoration hours are planned yet.',
  tileLivestream: 'Livestream',
  tileAdoration: 'Adoration',
  allHoursCovered: 'Every hour has two or more adorers.',
} as const)

/** The badge text of a broadcast status. */
export const livestreamStatusLabel = (status: number): string =>
  status === LIVESTREAM_STATUS.live ? 'Live' : status === LIVESTREAM_STATUS.ended ? 'Ended' : 'Upcoming'

/** The badge tone of a broadcast status. */
export const livestreamStatusTone = (status: number): 'danger' | 'info' | 'neutral' =>
  status === LIVESTREAM_STATUS.live ? 'danger' : status === LIVESTREAM_STATUS.upcoming ? 'info' : 'neutral'

/** The line under the title of the featured broadcast: the presider and the start in the browser's time zone. */
export const featuredDetailLine = (featured: LivestreamFeatured): string =>
  [featured.presider, formatUtcDateTime(featured.startsAt)].filter((part) => part !== '' && part !== '-').join(' - ')

/** The line under the title of an upcoming broadcast: the presider, the schedule text the admin typed and the start in the browser's time zone. */
export const upcomingDetailLine = (item: LivestreamUpcoming): string =>
  [item.presider, item.whenText, formatUtcDateTime(item.startsAt)].filter((part) => part !== '' && part !== '-').join(' - ')

/** The tile text of the featured broadcast: its title and status, or the empty text. */
export const livestreamTileLine = (featured: LivestreamFeatured | null | undefined): string =>
  featured ? `${featured.title} - ${livestreamStatusLabel(featured.status)}` : LIVESTREAM_TEXT.noFeatured

/** The picture of a video from its link: the poster YouTube serves for a youtube.com or youtu.be address; empty for any other site (the tile then shows its coloured picture). */
export const videoThumbnailUrl = (address: string): string => {
  let url: URL
  try {
    url = new URL(address)
  } catch {
    return ''
  }
  const host = url.hostname.replace(/^(www|m)\./, '')
  let id = ''
  if (host === 'youtu.be') id = url.pathname.slice(1).split('/')[0] ?? ''
  else if (host === 'youtube.com' || host === 'youtube-nocookie.com') id = url.searchParams.get('v') ?? /^\/(?:embed|shorts|live)\/([\w-]+)/.exec(url.pathname)?.[1] ?? ''
  return /^[\w-]{6,20}$/.test(id) ? `https://img.youtube.com/vi/${id}/hqdefault.jpg` : ''
}

/** The length of a video as `mm:ss`; empty when there is none. */
export const formatDuration = (seconds: number): string => {
  if (!Number.isFinite(seconds) || seconds <= 0) return ''
  const whole = Math.floor(seconds)
  const minutes = Math.floor(whole / 60)
  const rest = whole % 60
  return `${intToText(minutes)}:${rest < 10 ? '0' : ''}${intToText(rest)}`
}

/** The category chips: All plus each distinct category in the order of first appearance. */
export const videoCategories = (videos: readonly LivestreamVideo[]): string[] =>
  [VIDEO_CATEGORY_ALL, ...Array.from(new Set([...VIDEO_CATEGORIES, ...videos.map((video) => video.category).filter((category) => category !== '')]))]

/** The videos of one category chip (every video for All). */
export const videosOfCategory = (videos: readonly LivestreamVideo[], category: string): LivestreamVideo[] =>
  category === VIDEO_CATEGORY_ALL ? [...videos] : videos.filter((video) => video.category === category)

/** The label of a video's progress; empty when the member has not started it. */
export const videoProgressLabel = (progress: number): string =>
  progress === VIDEO_PROGRESS.watched ? 'Watched' : progress === VIDEO_PROGRESS.continueWatching ? 'Continue Watching' : ''

/** The 12-hour label of an hour of the day, `9:00 AM`; empty outside 0 to 23. */
export const hourLabel = (hour: number): string => {
  if (!Number.isInteger(hour) || hour < 0 || hour > 23) return ''
  return `${intToText(hour % 12 === 0 ? 12 : hour % 12)}:00 ${hour < 12 ? 'AM' : 'PM'}`
}

/** `1 adorer` or `N adorers`. */
export const adorersLine = (count: number): string => `${intToText(count)} ${count === 1 ? 'adorer' : 'adorers'}`

/** True when the hour has fewer than two adorers. */
export const needsAdorers = (hour: AdorationHour): boolean => hour.adorers < ADORATION_MIN_ADORERS

/** The day line of the adoration card: the date, and the location when there is one. */
export const adorationDayLine = (data: AdorationData): string =>
  [data.dayDate ? formatDate(data.dayDate) : '', data.location ?? ''].filter((part) => part !== '').join(' - ')

/** The tile text of the adoration: the member's own hour, else the count of hours that need adorers; the empty text when nothing is planned. */
export const adorationTileLine = (data: AdorationData | null | undefined): string => {
  if (!data?.dayDate) return LIVESTREAM_TEXT.noAdoration
  const mine = data.hours.find((hour) => hour.isMine)
  if (mine) return `Your hour: ${hourLabel(mine.startHour)}`
  const open = data.hours.filter(needsAdorers).length
  return open === 0 ? LIVESTREAM_TEXT.allHoursCovered : `${intToText(open)} ${open === 1 ? 'hour needs' : 'hours need'} adorers`
}

/** The id part of a category chip: the category without spaces or punctuation. */
export const videoCategoryKey = (category: string): string => category.replace(/[^A-Za-z0-9]/g, '')

/** The line under a homily title: the subtitle and the length. */
export const homilyLine = (homily: LivestreamHomily): string =>
  [homily.subtitle, formatDuration(homily.durationSeconds)].filter((part) => part !== '').join(' - ')

/**
 * The address that plays a stream inside the page: the embed address of a YouTube video, live address or channel (a channel plays its current live broadcast); empty for any other
 * site, which the member opens in a new tab instead.
 */
export const streamEmbedUrl = (address: string): string => {
  let url: URL
  try {
    url = new URL(address)
  } catch {
    return ''
  }
  const host = url.hostname.replace(/^(www|m)\./, '')
  if (host !== 'youtu.be' && host !== 'youtube.com' && host !== 'youtube-nocookie.com') return ''
  const channel = /^\/channel\/(UC[\w-]{10,})/.exec(url.pathname)?.[1]
  if (channel) return `https://www.youtube-nocookie.com/embed/live_stream?channel=${channel}`
  const id = host === 'youtu.be' ? url.pathname.slice(1).split('/')[0] ?? '' : url.searchParams.get('v') ?? /^\/(?:embed|shorts|live)\/([\w-]+)/.exec(url.pathname)?.[1] ?? ''
  return /^[\w-]{6,20}$/.test(id) ? `https://www.youtube-nocookie.com/embed/${id}` : ''
}
