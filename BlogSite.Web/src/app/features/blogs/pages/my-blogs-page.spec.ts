import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { AuthSessionService } from '../../../core/auth/auth-session.service';
import { BlogService } from '../data/blog.service';
import { Blog } from '../data/blog.model';
import { MyBlogsPage } from './my-blogs-page';

describe('MyBlogsPage', () => {
  const blogService = {
    getMyBlogs: vi.fn(),
    deleteMyBlog: vi.fn(),
  };
  let router: Router;
  let session: AuthSessionService;

  const blog: Blog = {
    id: 1,
    title: 'A complete thoughtful blog title',
    category: 'Development and Architecture',
    article: 'A complete article.',
    authorName: 'Reader',
    createdAt: '2026-06-10T12:00:00Z',
  };

  beforeEach(async () => {
    blogService.getMyBlogs.mockReset().mockReturnValue(of([blog]));
    blogService.deleteMyBlog.mockReset().mockReturnValue(of(void 0));
    sessionStorage.clear();
    await TestBed.configureTestingModule({
      imports: [MyBlogsPage],
      providers: [
        provideRouter([]),
        { provide: BlogService, useValue: blogService },
      ],
    }).compileComponents();
    router = TestBed.inject(Router);
    session = TestBed.inject(AuthSessionService);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  it('loads the signed-in user blogs when initialized', () => {
    const fixture = TestBed.createComponent(MyBlogsPage);
    fixture.detectChanges();

    expect(blogService.getMyBlogs).toHaveBeenCalledOnce();
    expect(fixture.componentInstance['blogs']()).toEqual([blog]);
  });

  it('deletes a blog and removes it from the displayed list', () => {
    const fixture = TestBed.createComponent(MyBlogsPage);
    fixture.detectChanges();

    fixture.componentInstance['deleteBlog'](blog);

    expect(blogService.deleteMyBlog).toHaveBeenCalledWith(blog.title);
    expect(fixture.componentInstance['blogs']()).toEqual([]);
  });

  it('clears the session and navigates home when logging out', () => {
    session.establish('test-token');
    const fixture = TestBed.createComponent(MyBlogsPage);

    fixture.componentInstance['logout']();

    expect(session.isAuthenticated()).toBe(false);
    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
  });
});
