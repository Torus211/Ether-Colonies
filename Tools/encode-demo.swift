import Foundation
import AVFoundation
import AppKit
import CoreVideo

let folder=URL(fileURLWithPath:CommandLine.arguments[1])
let output=URL(fileURLWithPath:CommandLine.arguments[2])
let frames=try FileManager.default.contentsOfDirectory(at:folder,includingPropertiesForKeys:nil).filter{$0.pathExtension=="png"}.sorted{$0.lastPathComponent<$1.lastPathComponent}
precondition(!frames.isEmpty,"No frames")
let first=NSImage(contentsOf:frames[0])!.cgImage(forProposedRect:nil,context:nil,hints:nil)!
let width=first.width,height=first.height
if FileManager.default.fileExists(atPath:output.path){try FileManager.default.removeItem(at:output)}
let writer=try AVAssetWriter(outputURL:output,fileType:.mp4)
let input=AVAssetWriterInput(mediaType:.video,outputSettings:[AVVideoCodecKey:AVVideoCodecType.h264,AVVideoWidthKey:width,AVVideoHeightKey:height,AVVideoCompressionPropertiesKey:[AVVideoAverageBitRateKey:3500000,AVVideoExpectedSourceFrameRateKey:16]])
input.expectsMediaDataInRealTime=false
let attrs:[String:Any]=[kCVPixelBufferPixelFormatTypeKey as String:kCVPixelFormatType_32ARGB,kCVPixelBufferWidthKey as String:width,kCVPixelBufferHeightKey as String:height,kCVPixelBufferCGImageCompatibilityKey as String:true,kCVPixelBufferCGBitmapContextCompatibilityKey as String:true]
let adapter=AVAssetWriterInputPixelBufferAdaptor(assetWriterInput:input,sourcePixelBufferAttributes:attrs)
writer.add(input);writer.startWriting();writer.startSession(atSourceTime:.zero)
for (index,file) in frames.enumerated(){
    while !input.isReadyForMoreMediaData{Thread.sleep(forTimeInterval:0.002)}
    try autoreleasepool{
        guard let image=NSImage(contentsOf:file)?.cgImage(forProposedRect:nil,context:nil,hints:nil) else{throw NSError(domain:"Frame",code:index)}
        var pixel:CVPixelBuffer?;CVPixelBufferCreate(kCFAllocatorDefault,width,height,kCVPixelFormatType_32ARGB,attrs as CFDictionary,&pixel)
        let buffer=pixel!;CVPixelBufferLockBaseAddress(buffer,[])
        let context=CGContext(data:CVPixelBufferGetBaseAddress(buffer),width:width,height:height,bitsPerComponent:8,bytesPerRow:CVPixelBufferGetBytesPerRow(buffer),space:CGColorSpaceCreateDeviceRGB(),bitmapInfo:CGImageAlphaInfo.noneSkipFirst.rawValue)!
        context.draw(image,in:CGRect(x:0,y:0,width:width,height:height));CVPixelBufferUnlockBaseAddress(buffer,[])
        guard adapter.append(buffer,withPresentationTime:CMTime(value:Int64(index),timescale:16)) else{throw writer.error ?? NSError(domain:"Encode",code:index)}
    }
    if index%160==0{print("Encoded \(index)/\(frames.count)")}
}
input.markAsFinished();let done=DispatchSemaphore(value:0);writer.finishWriting{done.signal()};done.wait()
if let error=writer.error{throw error}
print("Saved \(output.path): \(frames.count) frames, \(width)x\(height), \(Double(frames.count)/16)s")
