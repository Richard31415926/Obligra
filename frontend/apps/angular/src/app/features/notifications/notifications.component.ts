import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { PagedResponse, NotificationItem } from '../../core/models/api.models';
import { ApiService } from '../../core/services/api.service';
import { StatusPillComponent } from '../../shared/status-pill.component';

@Component({ selector: 'app-notifications', imports: [DatePipe, StatusPillComponent], templateUrl: './notifications.component.html', styleUrl: './notifications.component.scss', changeDetection: ChangeDetectionStrategy.OnPush })
// Use server-backed read state so notification changes survive a reload.
export class NotificationsComponent {
  readonly result=signal<PagedResponse<NotificationItem>|null>(null); readonly error=signal(''); readonly loading=signal(true);
  constructor(private readonly api:ApiService){this.load()}
  load():void{this.loading.set(true);this.api.notifications({page:1,pageSize:100}).subscribe({next:r=>{this.result.set(r);this.loading.set(false)},error:(e:Error)=>{this.error.set(e.message);this.loading.set(false)}})}
  read(id:string):void{this.api.markNotificationRead(id).subscribe({next:()=>this.load(),error:(e:Error)=>this.error.set(e.message)})}
  readAll():void{this.api.markAllNotificationsRead().subscribe({next:()=>this.load(),error:(e:Error)=>this.error.set(e.message)})}
}

