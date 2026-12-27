import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface Station {
  name: string;
  completed: number;
  waiting: number;
  isBottleneck: boolean;
  isStopped: boolean;
}

export interface RecentScan {
  scannedAt: string;
  station: string;
  bundleCode: string;
  quantity: number;
}

export interface DefectCount {
  type: string;
  quantity: number;
}

export interface Quality {
  checked: number;
  defective: number;
  defects: DefectCount[];
}

export interface DowntimeCount {
  reason: string;
  stops: number;
  seconds: number;
}

export interface Oee {
  station: string;
  value: number;
  availability: number;
  performance: number;
  quality: number;
  downtimes: DowntimeCount[];
}

export interface Dashboard {
  orderNo: string;
  productName: string;
  status: string;
  quantity: number;
  finished: number;
  stations: Station[];
  quality: Quality;
  oee: Oee | null;
  recentScans: RecentScan[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly http = inject(HttpClient);

  get(): Observable<Dashboard> {
    return this.http.get<Dashboard>('http://localhost:5035/api/dashboard');
  }
}
